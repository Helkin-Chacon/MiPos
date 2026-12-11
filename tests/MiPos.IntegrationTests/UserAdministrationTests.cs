using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using MiPos.Api.Responses;
using MiPos.Application.Identity.Responses;
using MiPos.Application.Organization.Requests;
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
    public async Task AuthorizedUsersManageOnlyTheirOwnBusinessUsers()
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

        Assert.Empty(await ListUsersAsync(client));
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
        Assert.Equal(RoleCodes.Cashier, employee.RoleCode);
        Assert.Equal(cashierRole.Name, employee.RoleName);
        Assert.True(employee.IsActive);
        var employeePath = $"{UsersPath}/{employee.Id}";
        await AuthorizeAsync(employeeClient, "EMPLOYEE", password);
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

        using var cashierResponse = await employeeClient.PostAsJsonAsync(UsersPath, new
        {
            username = "another-cashier", password, firstName = "Ana", lastName = "Ruiz",
            email = "another-cashier@example.com", roleId = cashierRole.Id
        });
        Assert.Equal(HttpStatusCode.Created, cashierResponse.StatusCode);
        var cashier = (await cashierResponse.Content.ReadFromJsonAsync<ApiResponse<UserResponse>>())!.Data!;
        using var forbiddenPromotion = await employeeClient.PutAsJsonAsync($"{UsersPath}/{cashier.Id}", new
        {
            cashier.Username, cashier.FirstName, cashier.LastName, cashier.Email, roleId = administratorRoleId
        });
        await ErrorHandlingTests.AssertApiError(forbiddenPromotion, 403);
    }

    private static async Task<User> AddBusinessAsync(MiPosDbContext database, string code, string password)
    {
        var business = await MiPosApiFactory.CreateBusinessService(database).CreateBusinessAsync(new CreateBusinessRequest
        {
            Name = code,
            Branch = new InitialBranchRequest { Name = "Principal" },
            Administrator = new InitialAdministratorRequest
            {
                Username = $"admin-{code}", FirstName = "Ana", LastName = "Ruiz", Email = $"admin-{code}@example.com", Password = password
            }
        }, CancellationToken.None);
        return await database.Users.SingleAsync(user => user.BusinessId == business.BusinessId);
    }

    private static async Task AuthorizeAsync(HttpClient client, string username, string password)
    {
        using var login = await client.PostAsJsonAsync("/api/v1/auth/login", new { username, password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var envelope = await login.Content.ReadFromJsonAsync<ApiResponse<LoginResponse>>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", envelope!.Data!.AccessToken);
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
