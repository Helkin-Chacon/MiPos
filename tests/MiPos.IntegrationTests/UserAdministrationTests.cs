using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using MiPos.Api.Responses;
using MiPos.Application.Identity.Responses;
using MiPos.Application.Organization.Requests;
using MiPos.Application.Organization.Responses;
using MiPos.Domain.Constants.Identity;
using MiPos.Domain.Entities.Identity;
using MiPos.Infrastructure.Persistence;
using Npgsql;

namespace MiPos.IntegrationTests;

public class UserAdministrationTests(MiPosApiFactory factory) : IClassFixture<MiPosApiFactory>
{
    private const string ConnectionVariable = "MIPOS_USERS_TEST_CONNECTION";
    private const string UsersPath = "/api/v1/users";
    private const string ExampleUserPath = UsersPath + "/3146b93f-00e7-47dc-b505-acddb331dbd2";

    [Theory]
    [InlineData("GET", UsersPath)]
    [InlineData("GET", ExampleUserPath)]
    [InlineData("POST", UsersPath)]
    [InlineData("PUT", ExampleUserPath)]
    [InlineData("PATCH", ExampleUserPath + "/status")]
    public async Task AdministrationRequiresJwtAndPermission(string method, string path)
    {
        using var anonymous = factory.CreateClient();
        using var anonymousRequest = new HttpRequestMessage(new HttpMethod(method), path);
        using var invalidRequest = new HttpRequestMessage(new HttpMethod(method), path);
        invalidRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "invalid-token");
        using var unauthorized = await anonymous.SendAsync(anonymousRequest);
        using var invalid = await anonymous.SendAsync(invalidRequest);
        await ErrorHandlingTests.AssertApiError(unauthorized, 401);
        await ErrorHandlingTests.AssertApiError(invalid, 401);

        using var unprivileged = MiPosApiFactory.CreateAuthenticatedClient(factory);
        using var unprivilegedRequest = new HttpRequestMessage(new HttpMethod(method), path);
        using var forbidden = await unprivileged.SendAsync(unprivilegedRequest);
        await ErrorHandlingTests.AssertApiError(forbidden, 403);
    }

    [PostgresFact]
    public async Task UserAdministrationUsesTheScopeHeaders()
    {
        var connection = Environment.GetEnvironmentVariable(ConnectionVariable)!;
        Assert.StartsWith("mipos_test_", new NpgsqlConnectionStringBuilder(connection).Database);
        var options = new DbContextOptionsBuilder<MiPosDbContext>().UseNpgsql(connection).Options;
        await using var database = new MiPosDbContext(options);
        Assert.Empty(await database.Database.GetAppliedMigrationsAsync());
        await database.Database.MigrateAsync();
        var password = Convert.ToHexString(RandomNumberGenerator.GetBytes(20));
        var owner = await AddBusinessAsync(database, "own", password);
        var foreign = await AddBusinessAsync(database, "foreign", password);
        var branchId = await database.Branches.Where(branch => branch.BusinessId == owner.BusinessId)
            .Select(branch => branch.Id).SingleAsync();
        var foreignBranchId = await database.Branches.Where(branch => branch.BusinessId == foreign.BusinessId)
            .Select(branch => branch.Id).SingleAsync();
        var cashierRole = await database.Roles.SingleAsync(role =>
            role.BusinessId == owner.BusinessId && role.Code == RoleCodes.Cashier);

        var administratorRoleId = await database.Roles.Where(role =>
            role.BusinessId == owner.BusinessId && role.Code == RoleCodes.Administrator)
            .Select(role => role.Id).SingleAsync();

        using var api = factory.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, config) =>
            config.AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:DefaultConnection"] = connection })));
        using var client = api.CreateClient();
        using var employeeClient = api.CreateClient();
        await AuthorizeAsync(client, owner.Username, password);

        using var invalidScope = new HttpRequestMessage(HttpMethod.Get, UsersPath);
        invalidScope.Headers.Add("X-Branch-Id", "invalid");
        using var invalidScopeResponse = await client.SendAsync(invalidScope);
        await ErrorHandlingTests.AssertApiError(invalidScopeResponse, 400);

        Assert.Empty(await ListUsersAsync(client));
        const string branchesPath = "/api/v1/branches";
        const string posSettingsPath = "/api/v1/pos-settings";
        using var secondBranchResponse = await client.PostAsJsonAsync(branchesPath, new { name = "Segunda" });
        Assert.Equal(HttpStatusCode.Created, secondBranchResponse.StatusCode);
        var secondBranch = (await secondBranchResponse.Content.ReadFromJsonAsync<
            ApiResponse<BranchResponse>>())!.Data!;
        var secondBranchId = secondBranch.Id;
        var ownerProfile = await client.GetFromJsonAsync<ApiResponse<UserProfileResponse>>("/api/v1/profile");
        Assert.Null(ownerProfile!.Data!.BranchId);
        Assert.Equal(new[] { branchId, secondBranchId }, ownerProfile.Data.Branches.Select(branch => branch.Id));
        Assert.Equal(new[] { "Principal", "Segunda" }, ownerProfile.Data.Branches.Select(branch => branch.Name));

        MiPosApiFactory.SetScopeHeader(client, "X-Branch-Id", branchId);
        using var ownerFirstBranch = await client.GetAsync(posSettingsPath);
        MiPosApiFactory.SetScopeHeader(client, "X-Branch-Id", secondBranchId);
        using var ownerSecondBranch = await client.GetAsync(posSettingsPath);
        MiPosApiFactory.SetScopeHeader(client, "X-Branch-Id", foreignBranchId);
        using var ownerForeignBranch = await client.GetAsync(posSettingsPath);
        Assert.Equal(HttpStatusCode.OK, ownerFirstBranch.StatusCode);
        Assert.Equal(HttpStatusCode.OK, ownerSecondBranch.StatusCode);
        await ErrorHandlingTests.AssertApiError(ownerForeignBranch, 404);

        using var foreignAssignment = await client.PostAsJsonAsync(UsersPath, new
        {
            username = "employee", password, firstName = "Ana", lastName = "Ruiz", email = "ana@example.com",
            roleId = cashierRole.Id
        });
        await ErrorHandlingTests.AssertApiError(foreignAssignment, 404);
        MiPosApiFactory.SetScopeHeader(client, "X-Branch-Id", branchId);
        using var foreignRole = await client.PostAsJsonAsync(UsersPath, new
        {
            username = "employee", password, firstName = "Ana", lastName = "Ruiz", email = "ana@example.com",
            roleId = foreign.RoleId
        });
        await ErrorHandlingTests.AssertApiError(foreignRole, 422);

        using var created = await client.PostAsJsonAsync(UsersPath, new
        {
            username = " Employee ", password, firstName = "Ana", lastName = "Ruiz", email = "ana@example.com",
            roleId = cashierRole.Id, businessId = foreign.BusinessId, isActive = false
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var employee = (await created.Content.ReadFromJsonAsync<ApiResponse<UserResponse>>())!.Data!;
        Assert.Equal("Employee", employee.Username);
        Assert.Equal(branchId, employee.BranchId);
        Assert.Equal(RoleCodes.Cashier, employee.RoleCode);
        Assert.Equal(cashierRole.Name, employee.RoleName);
        Assert.True(employee.IsActive);
        var employeePath = $"{UsersPath}/{employee.Id}";
        var employeeProfile = await AuthorizeAsync(employeeClient, "EMPLOYEE", password);
        Assert.Equal(branchId, employeeProfile.BranchId);
        Assert.Equal(branchId, Assert.Single(employeeProfile.Branches).Id);
        MiPosApiFactory.SetScopeHeader(employeeClient, "X-Branch-Id", null);
        using var missingBranchHeader = await employeeClient.GetAsync(branchesPath);
        await ErrorHandlingTests.AssertApiError(missingBranchHeader, 400);

        using var requestedBranch = new HttpRequestMessage(HttpMethod.Get, branchesPath);
        requestedBranch.Headers.Add("X-Branch-Id", secondBranchId.ToString());
        using var requestedBranchResponse = await employeeClient.SendAsync(requestedBranch);
        Assert.Equal(HttpStatusCode.OK, requestedBranchResponse.StatusCode);
        var availableBranches = await requestedBranchResponse.Content.ReadFromJsonAsync<ApiResponse<List<BranchResponse>>>();
        Assert.Equal(secondBranchId, Assert.Single(availableBranches!.Data!).Id);

        using var foreignBranchRequest = new HttpRequestMessage(HttpMethod.Get, branchesPath);
        foreignBranchRequest.Headers.Add("X-Branch-Id", foreignBranchId.ToString());
        using var foreignBranchResponse = await employeeClient.SendAsync(foreignBranchRequest);
        Assert.Equal(HttpStatusCode.OK, foreignBranchResponse.StatusCode);
        Assert.Empty((await foreignBranchResponse.Content.ReadFromJsonAsync<ApiResponse<List<BranchResponse>>>())!.Data!);

        using var ownerBranchRequest = new HttpRequestMessage(HttpMethod.Get, branchesPath);
        ownerBranchRequest.Headers.Add("X-Branch-Id", secondBranchId.ToString());
        using var ownerBranchResponse = await client.SendAsync(ownerBranchRequest);
        Assert.Equal(HttpStatusCode.OK, ownerBranchResponse.StatusCode);
        var ownerBranches = await ownerBranchResponse.Content.ReadFromJsonAsync<ApiResponse<List<BranchResponse>>>();
        Assert.Equal(new[] { branchId, secondBranchId }.Order(), ownerBranches!.Data!.Select(branch => branch.Id).Order());

        MiPosApiFactory.SetScopeHeader(employeeClient, "X-Branch-Id", branchId);
        using var ownPos = await employeeClient.GetAsync(posSettingsPath);
        MiPosApiFactory.SetScopeHeader(employeeClient, "X-Branch-Id", secondBranchId);
        using var otherPos = await employeeClient.GetAsync(posSettingsPath);
        using var employeePosUpdate = await employeeClient.PutAsJsonAsync(posSettingsPath, new { });
        Assert.Equal(HttpStatusCode.OK, ownPos.StatusCode);
        Assert.Equal(HttpStatusCode.OK, otherPos.StatusCode);
        var otherSettings = await otherPos.Content.ReadFromJsonAsync<ApiResponse<PosSettingsResponse>>();
        Assert.Equal(secondBranchId, otherSettings!.Data!.BranchId);
        await ErrorHandlingTests.AssertApiError(employeePosUpdate, 403);
        using var employeeList = await employeeClient.GetAsync(UsersPath);
        await ErrorHandlingTests.AssertApiError(employeeList, 403);
        using var ownProfile = await employeeClient.PutAsJsonAsync("/api/v1/profile", new
        {
            username = employee.Username, firstName = employee.FirstName, lastName = employee.LastName, email = employee.Email
        });
        Assert.Equal(HttpStatusCode.OK, ownProfile.StatusCode);

        var listedEmployee = Assert.Single(await ListUsersAsync(client));
        Assert.Equal(employee.Id, listedEmployee.Id);
        Assert.Equal(cashierRole.Name, listedEmployee.RoleName);
        var employeeDetails = await client.GetFromJsonAsync<ApiResponse<UserResponse>>(employeePath);
        Assert.Equal(employee.Id, employeeDetails!.Data!.Id);
        Assert.Equal(cashierRole.Name, employeeDetails.Data.RoleName);
        MiPosApiFactory.SetScopeHeader(client, "X-Branch-Id", secondBranchId);
        using var emptyBranchUsers = await client.GetAsync(UsersPath);
        MiPosApiFactory.SetScopeHeader(client, "X-Branch-Id", branchId);
        Assert.Equal(HttpStatusCode.OK, emptyBranchUsers.StatusCode);
        Assert.Empty((await emptyBranchUsers.Content.ReadFromJsonAsync<ApiResponse<List<UserResponse>>>())!.Data!);
        using var foreignDetails = await client.GetAsync($"{UsersPath}/{foreign.Id}");
        await ErrorHandlingTests.AssertApiError(foreignDetails, 404);

        using var duplicate = await client.PostAsJsonAsync(UsersPath, new
        {
            username = $" {foreign.Username.ToUpperInvariant()} ", password, firstName = "Ana", lastName = "Ruiz",
            email = "ana@example.com", roleId = cashierRole.Id
        });
        await ErrorHandlingTests.AssertApiError(duplicate, 409);
        Assert.Equal(employee.Id, Assert.Single(await ListUsersAsync(client)).Id);

        var profile = new
        {
            username = "supervisor", firstName = "María", lastName = "López", email = "maria@example.com",
            roleId = administratorRoleId, businessId = foreign.BusinessId, isActive = false, password = "ignored"
        };
        using var foreignUpdate = await client.PutAsJsonAsync($"{UsersPath}/{foreign.Id}", profile);
        await ErrorHandlingTests.AssertApiError(foreignUpdate, 404);
        using var foreignStatus = await client.PatchAsJsonAsync($"{UsersPath}/{foreign.Id}/status", new { isActive = false });
        await ErrorHandlingTests.AssertApiError(foreignStatus, 404);

        MiPosApiFactory.SetScopeHeader(client, "X-Branch-Id", null);
        var ownerStatusPath = $"{UsersPath}/{owner.Id}/status";
        using var lastAdministrator = await client.PatchAsJsonAsync(ownerStatusPath, new { isActive = false });
        await ErrorHandlingTests.AssertApiError(lastAdministrator, 403);
        using var lastAdministratorRole = await client.PutAsJsonAsync($"{UsersPath}/{owner.Id}", new
        {
            owner.Username, owner.FirstName, owner.LastName, owner.Email, roleId = cashierRole.Id
        });
        await ErrorHandlingTests.AssertApiError(lastAdministratorRole, 403);

        using var updated = await client.PutAsJsonAsync(employeePath, profile);
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        Assert.True((await updated.Content.ReadFromJsonAsync<ApiResponse<bool>>())!.Data);
        Assert.Equal(RoleCodes.Administrator, Assert.Single(await ListUsersAsync(client)).RoleCode);
        var updatedEmployee = await database.Users.AsNoTracking().SingleAsync(user => user.Id == employee.Id);
        Assert.Equal("supervisor", updatedEmployee.Username);
        Assert.Equal("María", updatedEmployee.FirstName);
        Assert.Equal("López", updatedEmployee.LastName);
        Assert.Equal("maria@example.com", updatedEmployee.Email);
        Assert.Equal(administratorRoleId, updatedEmployee.RoleId);
        Assert.True(updatedEmployee.IsActive);
        await AuthorizeAsync(employeeClient, updatedEmployee.Username, password);

        using var forbiddenBusinessUpdate = await employeeClient.PutAsJsonAsync(
            $"/api/v1/businesses/{owner.BusinessId}", new { name = "Cambio de negocio" });
        using var forbiddenBranchCreation = await employeeClient.PostAsJsonAsync(branchesPath, new { name = "Otra sede" });
        using var forbiddenBranchUpdate = await employeeClient.PutAsJsonAsync(
            $"/api/v1/branches/{branchId}", new { name = "Cambio de sede" });
        await ErrorHandlingTests.AssertApiError(forbiddenBusinessUpdate, 403);
        await ErrorHandlingTests.AssertApiError(forbiddenBranchCreation, 403);
        await ErrorHandlingTests.AssertApiError(forbiddenBranchUpdate, 403);

        MiPosApiFactory.SetScopeHeader(client, "X-Branch-Id", null);
        using var selfDeactivation = await client.PatchAsJsonAsync(ownerStatusPath, new { isActive = false });
        await ErrorHandlingTests.AssertApiError(selfDeactivation, 403);
        using var missingStatus = await client.PatchAsJsonAsync(employeePath + "/status", new { });
        await ErrorHandlingTests.AssertApiError(missingStatus, 400);
        using var deactivated = await client.PatchAsJsonAsync(employeePath + "/status", new { isActive = false });
        Assert.Equal(HttpStatusCode.OK, deactivated.StatusCode);
        Assert.False(await database.Users.Where(user => user.Id == employee.Id).Select(user => user.IsActive).SingleAsync());
        Assert.False(Assert.Single(await ListUsersAsync(client)).IsActive);
        using var disabledLogin = await employeeClient.PostAsJsonAsync("/api/v1/auth/login",
            new { username = updatedEmployee.Username, password });
        await ErrorHandlingTests.AssertApiError(disabledLogin, 401);

        using var activated = await client.PatchAsJsonAsync(employeePath + "/status", new { isActive = true });
        Assert.Equal(HttpStatusCode.OK, activated.StatusCode);
        Assert.True(await database.Users.Where(user => user.Id == employee.Id).Select(user => user.IsActive).SingleAsync());
        await AuthorizeAsync(employeeClient, updatedEmployee.Username, password);

        var newAdministrator = new
        {
            username = "another-admin", password, firstName = "Ana", lastName = "Ruiz",
            email = "another-admin@example.com", roleId = administratorRoleId
        };
        using var forbiddenAdministrator = await employeeClient.PostAsJsonAsync(UsersPath, newAdministrator);
        await ErrorHandlingTests.AssertApiError(forbiddenAdministrator, 403);
        MiPosApiFactory.SetScopeHeader(client, "X-Branch-Id", branchId);
        using var allowedAdministrator = await client.PostAsJsonAsync(UsersPath, newAdministrator);
        Assert.Equal(HttpStatusCode.Created, allowedAdministrator.StatusCode);
        var otherAdministrator = (await allowedAdministrator.Content.ReadFromJsonAsync<ApiResponse<UserResponse>>())!.Data!;
        var otherAdministratorPath = $"{UsersPath}/{otherAdministrator.Id}";
        Assert.Equal(employee.Id, Assert.Single(await ListUsersAsync(employeeClient)).Id);
        Assert.Contains(await ListUsersAsync(client), user => user.Id == otherAdministrator.Id);

        using var hiddenAdministrator = await employeeClient.GetAsync(otherAdministratorPath);
        await ErrorHandlingTests.AssertApiError(hiddenAdministrator, 404);
        using var visibleAdministrator = await client.GetAsync(otherAdministratorPath);
        Assert.Equal(HttpStatusCode.OK, visibleAdministrator.StatusCode);

        var administratorUpdate = new
        {
            otherAdministrator.Username, firstName = "María", otherAdministrator.LastName,
            otherAdministrator.Email, roleId = administratorRoleId
        };
        using var forbiddenUpdate = await employeeClient.PutAsJsonAsync(otherAdministratorPath, administratorUpdate);
        await ErrorHandlingTests.AssertApiError(forbiddenUpdate, 403);
        using var forbiddenDeactivation = await employeeClient.PatchAsJsonAsync(otherAdministratorPath + "/status",
            new { isActive = false });
        await ErrorHandlingTests.AssertApiError(forbiddenDeactivation, 403);

        using var allowedUpdate = await client.PutAsJsonAsync(otherAdministratorPath, administratorUpdate);
        Assert.Equal(HttpStatusCode.OK, allowedUpdate.StatusCode);
        using var allowedDeactivation = await client.PatchAsJsonAsync(otherAdministratorPath + "/status",
            new { isActive = false });
        Assert.Equal(HttpStatusCode.OK, allowedDeactivation.StatusCode);

        using var forbiddenOwner = await client.PostAsJsonAsync(UsersPath, new
        {
            username = "another-owner", password, firstName = "Ana", lastName = "Ruiz",
            email = "another-owner@example.com", roleId = owner.RoleId
        });
        await ErrorHandlingTests.AssertApiError(forbiddenOwner, 403);

        MiPosApiFactory.SetScopeHeader(employeeClient, "X-Branch-Id", secondBranchId);
        using var cashierResponse = await employeeClient.PostAsJsonAsync(UsersPath, new
        {
            username = "another-cashier", password, firstName = "Ana", lastName = "Ruiz",
            email = "another-cashier@example.com", roleId = cashierRole.Id
        });
        Assert.Equal(HttpStatusCode.Created, cashierResponse.StatusCode);
        var cashier = (await cashierResponse.Content.ReadFromJsonAsync<ApiResponse<UserResponse>>())!.Data!;
        Assert.Equal(secondBranchId, cashier.BranchId);
        using var forbiddenPromotion = await employeeClient.PutAsJsonAsync($"{UsersPath}/{cashier.Id}", new
        {
            cashier.Username, cashier.FirstName, cashier.LastName, cashier.Email, roleId = administratorRoleId
        });
        await ErrorHandlingTests.AssertApiError(forbiddenPromotion, 403);

        await database.Branches.Where(branch => branch.Id == secondBranchId)
            .ExecuteUpdateAsync(branches => branches.SetProperty(branch => branch.IsActive, false));
        var profileWithInactiveBranch = await client.GetFromJsonAsync<ApiResponse<UserProfileResponse>>("/api/v1/profile");
        Assert.Equal(branchId, Assert.Single(profileWithInactiveBranch!.Data!.Branches).Id);
    }

    private static async Task<User> AddBusinessAsync(MiPosDbContext database, string code, string password)
    {
        var business = await MiPosApiFactory.CreateBusinessService(database).CreateBusinessAsync(new CreateBusinessRequest
        {
            Name = code,
            Branches = [new InitialBranchRequest { Name = "Principal" }],
            Administrator = new InitialAdministratorRequest
            {
                Username = $"admin-{code}", FirstName = "Ana", LastName = "Ruiz", Email = $"admin-{code}@example.com", Password = password
            }
        }, CancellationToken.None);
        return await database.Users.SingleAsync(user => user.BusinessId == business.BusinessId);
    }

    internal static async Task<UserProfileResponse> AuthorizeAsync(HttpClient client, string username, string password)
    {
        using var login = await client.PostAsJsonAsync("/api/v1/auth/login", new { username, password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var envelope = await login.Content.ReadFromJsonAsync<ApiResponse<LoginResponse>>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", envelope!.Data!.AccessToken);
        MiPosApiFactory.SetScopeHeader(client, "X-Business-Id", null);
        MiPosApiFactory.SetScopeHeader(client, "X-Branch-Id", null);

        var response = await client.GetFromJsonAsync<ApiResponse<UserProfileResponse>>("/api/v1/profile");
        var profile = response!.Data!;
        MiPosApiFactory.SetScopeHeader(client, "X-Business-Id", profile.BusinessId);
        MiPosApiFactory.SetScopeHeader(client, "X-Branch-Id", profile.BranchId);
        return profile;
    }

    private static async Task<List<UserResponse>> ListUsersAsync(HttpClient client)
    {
        using var response = await client.GetAsync(UsersPath);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ApiResponse<List<UserResponse>>>())!.Data!;
    }

    private sealed class PostgresFactAttribute : FactAttribute
    {
        public PostgresFactAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(ConnectionVariable)))
            {
                Skip = $"Set {ConnectionVariable} to a disposable empty mipos_test_ database.";
            }
        }
    }
}
