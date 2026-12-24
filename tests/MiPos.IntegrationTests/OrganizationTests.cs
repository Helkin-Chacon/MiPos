using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using MiPos.Api.Responses;
using MiPos.Application.CashRegisters.Responses;
using MiPos.Application.Organization.Requests;
using MiPos.Application.Organization.Responses;
using MiPos.Application.RestaurantTables.Requests;
using MiPos.Application.RestaurantTables.Responses;
using MiPos.Application.Typologies.Responses;
using MiPos.Domain.Constants.Catalog;
using MiPos.Domain.Constants.Identity;
using MiPos.Domain.Entities.CashRegisters;
using MiPos.Domain.Entities.Identity;
using MiPos.Domain.Entities.Organization;
using MiPos.Domain.Enums.Organization;
using MiPos.Domain.Enums.Typologies;
using MiPos.Infrastructure.Persistence;
using Npgsql;

namespace MiPos.IntegrationTests;

public sealed class OrganizationTests(MiPosApiFactory factory)
    : IClassFixture<MiPosApiFactory>
{
    private const string TestConnectionVariable = "MIPOS_ORGANIZATION_TEST_CONNECTION";
    private const string BusinessesPath = "/api/v1/businesses";

    [Fact]
    public async Task BusinessDetailsRequireAuthentication()
    {
        using var client = factory.CreateClient();
        using var response = await client.GetAsync($"{BusinessesPath}/{Guid.NewGuid()}");
        await ErrorHandlingTests.AssertApiError(response, 401);
    }

    [Fact]
    public async Task InvalidRequestsKeepTheValidationEnvelope()
    {
        using var client = MiPosApiFactory.CreateAuthenticatedClient(factory);
        var missingBranch = NewBusiness();
        missingBranch.Branches = null!;
        using var missingBranchResponse = await client.PostAsJsonAsync(BusinessesPath, missingBranch);
        await ErrorHandlingTests.AssertApiError(missingBranchResponse, 400);

        var emptyBranches = NewBusiness();
        emptyBranches.Branches = [];
        using var emptyBranchesResponse = await client.PostAsJsonAsync(BusinessesPath, emptyBranches);
        await ErrorHandlingTests.AssertApiError(emptyBranchesResponse, 400);

        var missingAdministrator = NewBusiness();
        missingAdministrator.Administrator = null!;
        using var missingAdministratorResponse = await client.PostAsJsonAsync(BusinessesPath, missingAdministrator);
        await ErrorHandlingTests.AssertApiError(missingAdministratorResponse, 400);

        var invalidEmail = NewBusiness();
        invalidEmail.Administrator.Email = "invalid-email";
        using var invalidEmailResponse = await client.PostAsJsonAsync(BusinessesPath, invalidEmail);
        await ErrorHandlingTests.AssertApiError(invalidEmailResponse, 400);

    }

    [Theory]
    [InlineData("GET", BusinessesPath)]
    [InlineData("PATCH", BusinessesPath + "/00000000-0000-0000-0000-000000000001")]
    [InlineData("PATCH", "/api/v1/branches/00000000-0000-0000-0000-000000000001")]
    public async Task UnneededAdministrationMethodsAreUnavailable(string method, string path)
    {
        using var client = MiPosApiFactory.CreateAuthenticatedClient(factory);
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        using var response = await client.SendAsync(request);
        await ErrorHandlingTests.AssertApiError(response, 405);
    }

    [Fact]
    public void OrganizationModelContainsOnlyTheSpecifiedIndexesAndRelationships()
    {
        using var context = new MiPosDbContext(new DbContextOptionsBuilder<MiPosDbContext>().UseNpgsql().Options);
        var model = context.GetService<IDesignTimeModel>().Model.GetRelationalModel();
        var businesses = model.FindTable("businesses", null)!;
        var branches = model.FindTable("branches", null)!;

        Assert.Null(businesses.FindColumn("code"));
        Assert.Null(branches.FindColumn("code"));
        Assert.Empty(businesses.Indexes);
        Assert.Equal(3, branches.Indexes.Count());
        Assert.Single(branches.Indexes, index => index.IsUnique);
        Assert.Equal(new[] { "department_id", "municipality_id" },
            branches.Indexes.Where(index => !index.IsUnique).Select(index => Assert.Single(index.Columns).Name).Order());
        Assert.Contains(branches.Indexes, index => index.Columns.Select(column => column.Name).SequenceEqual(["id", "business_id"]));
        Assert.Equal(new[] { "businesses", "typologies", "typologies", "typologies" },
            branches.ForeignKeyConstraints.Select(key => key.PrincipalTable.Name).Order());
        foreach (var column in new[] { "department_id", "municipality_id" })
        {
            var foreignKey = Assert.Single(branches.ForeignKeyConstraints, key => key.Name == $"fk_branches_{column}");
            Assert.Equal("typologies", foreignKey.PrincipalTable.Name);
            Assert.Equal(ReferentialAction.NoAction, foreignKey.OnDeleteAction);
            Assert.Equal(column, Assert.Single(foreignKey.Columns).Name);
            Assert.True(branches.FindColumn(column)!.IsNullable);
        }

        Assert.Equal("varchar(500)", businesses.FindColumn("logo_path")!.StoreType);
        Assert.Equal("varchar(254)", businesses.FindColumn("email")!.StoreType);
        Assert.Equal("char(2)", businesses.FindColumn("country_code")!.StoreType);
        Assert.Equal("char(3)", businesses.FindColumn("currency_code")!.StoreType);
        Assert.Equal("timestamp with time zone", branches.FindColumn("created_at")!.StoreType);
        Assert.Equal(1L, branches.FindColumn("version")!.DefaultValue);
        Assert.False(context.Database.HasPendingModelChanges());
    }

    [PostgresFact]
    public async Task OrganizationEndpointsPersistRulesAndVersionsInPostgres()
    {
        var connection = Environment.GetEnvironmentVariable(TestConnectionVariable)!;
        var database = new NpgsqlConnectionStringBuilder(connection).Database;
        Assert.StartsWith("mipos_test_", database);
        var options = new DbContextOptionsBuilder<MiPosDbContext>().UseNpgsql(connection).Options;
        await using var setup = new MiPosDbContext(options);
        Assert.Empty(await setup.Database.GetAppliedMigrationsAsync());
        await setup.Database.MigrateAsync();
        Assert.Equal(33, await setup.Typologies.CountAsync(item => item.GroupId == (int)TypologyGroup.Department));
        Assert.Equal(1103, await setup.Typologies.CountAsync(item => item.GroupId == (int)TypologyGroup.Municipality));

        using var api = factory.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, config) =>
            config.AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:DefaultConnection"] = connection })));
        using var client = MiPosApiFactory.CreateAuthenticatedClient(api);

        var request = NewBusiness();
        request.LogoPath = "logos/market.svg";
        request.Email = "market@example.com";
        var casanareId = await setup.Typologies.Where(item => item.GroupId == (int)TypologyGroup.Department && item.Code == "85")
            .Select(item => item.Id).SingleAsync();
        var yopalId = await setup.Typologies.Where(item => item.GroupId == (int)TypologyGroup.Municipality && item.Code == "85001")
            .Select(item => item.Id).SingleAsync();
        request.Branches[0].Address = "Calle 10";
        request.Branches[0].Phone = "3001234567";
        request.Branches[0].OperationModeId = (int)OperationMode.CashRegisterAndWaiters;
        request.Branches[0].UsesTables = true;
        request.Branches[0].TableCount = 3;
        request.Branches.Add(new InitialBranchRequest
        {
            Name = "Norte",
            Address = "Calle 20",
            Phone = "3007654321",
            OperationModeId = (int)OperationMode.CashRegisterOnly,
            UsesTables = true,
            TableCount = 2
        });
        request.InventoryMode = InventoryMode.Shared;
        request.PriceMode = PriceMode.PerBranch;
        var (registration, business) = await RegisterBusinessAsync(client, request);
        Assert.Equal(2, registration.BranchIds.Count);
        Assert.Equal(registration.BranchId, registration.BranchIds[0]);
        var north = await setup.Branches.AsNoTracking().SingleAsync(branch => branch.Id == registration.BranchIds[1]);
        var northTables = await setup.RestaurantTables.AsNoTracking()
            .Where(table => table.BusinessId == business.Id && table.BranchId == north.Id)
            .OrderBy(table => table.SortOrder).Select(table => table.Name).ToListAsync();
        Assert.Equal(new[] { "Mesa 1", "Mesa 2" }, northTables);
        var firstBranch = await setup.Branches.AsNoTracking().SingleAsync(item => item.Id == registration.BranchId);
        Assert.Equal(business.Id, firstBranch.BusinessId);
        Assert.Equal(request.Branches[0].Name, firstBranch.Name);
        Assert.Equal(casanareId, firstBranch.DepartmentId);
        Assert.Equal(yopalId, firstBranch.MunicipalityId);
        Assert.Equal(request.Branches[0].Address, firstBranch.Address);
        Assert.Equal(request.Branches[0].Phone, firstBranch.Phone);
        Assert.Equal(request.Branches[0].OperationModeId, firstBranch.OperationModeId);
        Assert.Equal("America/Bogota", firstBranch.TimeZone);
        Assert.True(firstBranch.IsActive);
        Assert.True(firstBranch.UsesTables);
        var initialTables = await setup.RestaurantTables.AsNoTracking()
            .Where(table => table.BusinessId == business.Id && table.BranchId == firstBranch.Id)
            .OrderBy(table => table.SortOrder).ToListAsync();
        Assert.Equal(new[] { "Mesa 1", "Mesa 2", "Mesa 3" }, initialTables.Select(table => table.Name));
        Assert.Equal(InventoryMode.Shared, business.InventoryMode);
        Assert.Equal(PriceMode.PerBranch, business.PriceMode);
        AssertDefaultPosSettings(firstBranch);
        Assert.Equal(business.Id, north.BusinessId);
        Assert.Equal(request.Branches[1].Name, north.Name);
        Assert.Equal(casanareId, north.DepartmentId);
        Assert.Equal(yopalId, north.MunicipalityId);
        Assert.Equal(request.Branches[1].Address, north.Address);
        Assert.Equal(request.Branches[1].Phone, north.Phone);
        Assert.Equal(request.Branches[1].OperationModeId, north.OperationModeId);
        Assert.Equal("America/Bogota", north.TimeZone);
        Assert.True(north.IsActive);
        Assert.True(north.UsesTables);
        AssertDefaultPosSettings(north);
        var comboCategory = await setup.Categories.AsNoTracking().SingleAsync(category =>
            category.BusinessId == business.Id && category.Code == CategoryCodes.Combos);
        Assert.Equal("Combos", comboCategory.Name);
        Assert.True(comboCategory.IsActive);

        var administrator = await setup.Users.SingleAsync(user => user.Id == registration.AdministratorId);
        Assert.Equal(business.Id, administrator.BusinessId);
        var administratorRole = await setup.Roles.SingleAsync(role => role.Id == administrator.RoleId);
        Assert.Equal(RoleCodes.SuperAdmin, administratorRole.Code);
        Assert.Equal(business.Id, administratorRole.BusinessId);
        Assert.Equal("ADMIN@MARKET", administrator.NormalizedUsername);
        Assert.Equal(request.Administrator.FirstName, administrator.FirstName);
        Assert.Equal(request.Administrator.LastName, administrator.LastName);
        Assert.Equal(request.Administrator.Email, administrator.Email);
        Assert.NotEqual(request.Administrator.Password, administrator.PasswordHash);
        Assert.Equal(PasswordVerificationResult.Success,
            new PasswordHasher<User>().VerifyHashedPassword(administrator, administrator.PasswordHash, request.Administrator.Password));
        Assert.Equal("CO", business.CountryCode);
        Assert.Equal("COP", business.CurrencyCode);
        Assert.Equal("America/Bogota", business.TimeZone);
        Assert.Equal(request.LogoPath, business.LogoPath);
        Assert.Equal(request.Email, business.Email);
        Assert.True(business.IsActive);
        Assert.Equal(1, business.Version);
        Assert.Equal(DateTimeKind.Utc, business.CreatedAt.Kind);
        Assert.Equal(business.CreatedAt, business.UpdatedAt);
        var invalidBranch = NewBusiness(suffix: "invalid-branch");
        invalidBranch.Branches[0].OperationModeId = (int)DeviceType.CashRegister;
        using var failedRegistration = await client.PostAsJsonAsync(BusinessesPath, invalidBranch);
        await ErrorHandlingTests.AssertApiError(failedRegistration, 422);
        Assert.Equal(1, await setup.Businesses.CountAsync());
        Assert.Equal(2, await setup.Branches.CountAsync());
        Assert.Equal(1, await setup.Users.CountAsync());

        var invalidSecondBranch = NewBusiness(suffix: "invalid-second-branch");
        invalidSecondBranch.Branches[0].UsesTables = true;
        invalidSecondBranch.Branches[0].TableCount = 1;
        invalidSecondBranch.Branches.Add(new InitialBranchRequest { Name = "Inválida", TableCount = 1 });
        using var failedSecondBranch = await client.PostAsJsonAsync(BusinessesPath, invalidSecondBranch);
        await ErrorHandlingTests.AssertApiError(failedSecondBranch, 422);
        Assert.Equal(1, await setup.Businesses.CountAsync());
        Assert.Equal(2, await setup.Branches.CountAsync());
        Assert.Equal(5, await setup.RestaurantTables.CountAsync());
        Assert.Equal(1, await setup.Users.CountAsync());

        await setup.Typologies.Where(item => item.Id == yopalId)
            .ExecuteUpdateAsync(items => items.SetProperty(item => item.IsActive, false));
        using var inactiveLocation = await client.PostAsJsonAsync(BusinessesPath, NewBusiness(suffix: "inactive-location"));
        await ErrorHandlingTests.AssertApiError(inactiveLocation, 422);
        Assert.Equal(1, await setup.Businesses.CountAsync());
        Assert.Equal(2, await setup.Branches.CountAsync());
        Assert.Equal(1, await setup.Users.CountAsync());
        await setup.Typologies.Where(item => item.Id == yopalId)
            .ExecuteUpdateAsync(items => items.SetProperty(item => item.IsActive, true));

        var assignmentsBeforeFailure = await setup.RolePermissions.CountAsync();
        var duplicateUsername = NewBusiness(suffix: "duplicate-username");
        duplicateUsername.Administrator.Username = "  ADMIN@MARKET  ";
        using var duplicateAdministrator = await client.PostAsJsonAsync(BusinessesPath, duplicateUsername);
        var duplicateError = await ErrorHandlingTests.AssertApiError(duplicateAdministrator, 409);
        Assert.Equal("Usuario duplicado", duplicateError.GetProperty("title").GetString());
        Assert.Equal(1, await setup.Businesses.CountAsync());
        Assert.Equal(2, await setup.Branches.CountAsync());
        Assert.Equal(3, await setup.Roles.CountAsync());
        Assert.Equal(assignmentsBeforeFailure, await setup.RolePermissions.CountAsync());
        Assert.Equal(1, await setup.Users.CountAsync());

        var (_, inactive) = await RegisterBusinessAsync(client, NewBusiness(suffix: "inactive"));
        using var deactivate = await client.PutAsJsonAsync($"{BusinessesPath}/{inactive.Id}", new UpdateBusinessRequest
        {
            Name = inactive.Name,
            IsActive = false
        });
        Assert.False((await ReadAsync<BusinessResponse>(deactivate, HttpStatusCode.OK)).IsActive);
        using var inactiveBranch = await client.PostAsJsonAsync("/api/v1/branches", NewBranch());
        await ErrorHandlingTests.AssertApiError(inactiveBranch, 409);
        MiPosApiFactory.SetScopeHeader(client, "X-Business-Id", Guid.NewGuid());
        using var missingBusiness = await client.PostAsJsonAsync("/api/v1/branches", NewBranch());
        await ErrorHandlingTests.AssertApiError(missingBusiness, 404);

        await UserAdministrationTests.AuthorizeAsync(client, request.Administrator.Username, request.Administrator.Password);
        var branchesPath = "/api/v1/branches";
        using var missingBranchName = await client.PostAsJsonAsync(branchesPath, new { });
        await ErrorHandlingTests.AssertApiError(missingBranchName, 400);
        const string branchDetailsPath = "/api/v1/branches";
        var branch = await CreateAsync<BranchResponse>(client, branchesPath, NewBranch(), branchDetailsPath);
        Assert.Equal(business.Id, branch.BusinessId);
        Assert.Equal((int)OperationMode.CashRegisterOnly, branch.OperationModeId);
        Assert.Equal(business.TimeZone, branch.TimeZone);
        Assert.False(branch.UsesTables);
        Assert.False(await setup.RestaurantTables.AnyAsync(table => table.BranchId == branch.Id));

        using var invalidTables = await client.PostAsJsonAsync(branchesPath, new { name = "Sin mesas", tableCount = 1 });
        await ErrorHandlingTests.AssertApiError(invalidTables, 422);
        Assert.True(branch.IsActive);
        Assert.Equal(1, branch.Version);
        AssertDefaultPosSettings(await setup.Branches.AsNoTracking().SingleAsync(item => item.Id == branch.Id));
        using var wrongMode = await client.PostAsJsonAsync(branchesPath,
            NewBranch(operationModeId: (int)DeviceType.CashRegister));
        await ErrorHandlingTests.AssertApiError(wrongMode, 422);
        await setup.Typologies.Where(typology => typology.Id == (int)OperationMode.CashRegisterAndWaiters)
            .ExecuteUpdateAsync(typologies => typologies.SetProperty(typology => typology.IsActive, false));
        using var inactiveMode = await client.PostAsJsonAsync(branchesPath,
            NewBranch(operationModeId: (int)OperationMode.CashRegisterAndWaiters));
        await ErrorHandlingTests.AssertApiError(inactiveMode, 422);

        var (_, other) = await RegisterBusinessAsync(client, NewBusiness(suffix: "other"));
        var duplicateAtDatabase = await Assert.ThrowsAsync<PostgresException>(() =>
            setup.Users.Where(user => user.BusinessId == other.Id).ExecuteUpdateAsync(setters =>
                setters.SetProperty(user => user.NormalizedUsername, administrator.NormalizedUsername)));
        Assert.Equal(PostgresErrorCodes.UniqueViolation, duplicateAtDatabase.SqlState);

        var explicitTimeZone = await CreateAsync<BranchResponse>(client, "/api/v1/branches",
            NewBranch(timeZone: "UTC"), branchDetailsPath);
        Assert.Equal("UTC", explicitTimeZone.TimeZone);
        await UserAdministrationTests.AuthorizeAsync(client, request.Administrator.Username, request.Administrator.Password);
        using var foreignBranch = await client.GetAsync($"{branchDetailsPath}/{explicitTimeZone.Id}");
        await ErrorHandlingTests.AssertApiError(foreignBranch, 404);
        MiPosApiFactory.SetScopeHeader(client, "X-Business-Id", other.Id);
        using var headerSelectedBranch = await client.GetAsync($"{branchDetailsPath}/{explicitTimeZone.Id}");
        Assert.Equal(explicitTimeZone.Id, (await ReadAsync<BranchResponse>(headerSelectedBranch, HttpStatusCode.OK)).Id);
        MiPosApiFactory.SetScopeHeader(client, "X-Business-Id", business.Id);
        var branches = await client.GetFromJsonAsync<ApiResponse<List<BranchResponse>>>(branchesPath);
        Assert.Equal(new[] { branch.Id, firstBranch.Id, north.Id }.Order(), branches!.Data!.Select(item => item.Id).Order());

        await using var concurrent = new MiPosDbContext(options);
        var current = await setup.Branches.SingleAsync(entity => entity.Id == branch.Id);
        var stale = await concurrent.Branches.SingleAsync(entity => entity.Id == branch.Id);
        current.Version++;
        stale.Version++;
        await setup.SaveChangesAsync();
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => concurrent.SaveChangesAsync());
        await AssertGeographyAsync(client, setup, business, branch, explicitTimeZone);
        await AssertTableManagementAsync(client, business.Id, firstBranch.Id, north.Id, other.Id);
        await AssertPosSettingsAsync(api, client, firstBranch.Id, explicitTimeZone.Id);
        using var withTables = await client.PostAsJsonAsync(branchesPath,
            new { name = "Con mesas", usesTables = true, tableCount = 2 });
        var additionalBranch = await ReadAsync<BranchResponse>(withTables, HttpStatusCode.Created);
        Assert.Equal(2, await setup.RestaurantTables.CountAsync(table =>
            table.BusinessId == business.Id && table.BranchId == additionalBranch.Id));
        await AssertCashRegisterOpeningAsync(client, setup, registration, north.Id, additionalBranch.Id);
    }

    private static async Task AssertCashRegisterOpeningAsync(HttpClient client, MiPosDbContext database,
        CreateBusinessResponse registration, Guid northId, Guid additionalBranchId)
    {
        const string path = "/api/v1/cash-register-sessions";
        var registers = await database.CashRegisters.AsNoTracking()
            .Where(register => register.BusinessId == registration.BusinessId).ToListAsync();
        var branchIds = await database.Branches.Where(branch => branch.BusinessId == registration.BusinessId)
            .Select(branch => branch.Id).ToListAsync();
        Assert.Equal(branchIds.Order(), registers.Select(register => register.BranchId).Order());
        Assert.Contains(registers, register => register.BranchId == additionalBranchId);
        Assert.All(registers, register => Assert.Equal(CashRegister.MainCode, register.Code));

        MiPosApiFactory.SetScopeHeader(client, "X-Branch-Id", registration.BranchId);
        var current = await client.GetFromJsonAsync<ApiResponse<CashRegisterSessionResponse>>($"{path}/current");
        Assert.Null(current!.Data);
        Assert.Null(current.Error);

        using var invalid = await client.PostAsJsonAsync(path, new { openingAmount = 0.001m });
        await ErrorHandlingTests.AssertApiError(invalid, 422);
        using var opened = await client.PostAsJsonAsync(path, new { openingAmount = 0m });
        var session = await ReadAsync<CashRegisterSessionResponse>(opened, HttpStatusCode.Created);
        Assert.Equal(registration.BranchId, session.BranchId);
        Assert.Equal(registration.AdministratorId, session.OpenedByUserId);
        Assert.Equal(registration.AdministratorId, session.ResponsibleUserId);
        Assert.Equal("Ana Gómez", session.ResponsibleUserName);
        Assert.Equal(CashRegisterSession.OpenStatus, session.Status);
        Assert.Equal(0m, session.OpeningAmount);

        var branchesWithSession = await client.GetFromJsonAsync<ApiResponse<List<BranchResponse>>>("/api/v1/branches");
        var listedSession = Assert.Single(branchesWithSession!.Data!, branch => branch.Id == registration.BranchId)
            .OpenCashRegisterSession;
        Assert.NotNull(listedSession);
        Assert.Equal((session.Id, session.ResponsibleUserId, session.ResponsibleUserName),
            (listedSession.Id, listedSession.ResponsibleUserId, listedSession.ResponsibleUserName));
        Assert.Equal(session.OpenedAt.Ticks / 10, listedSession.OpenedAt.Ticks / 10);
        Assert.Null(Assert.Single(branchesWithSession.Data!, branch => branch.Id == northId).OpenCashRegisterSession);

        using var stored = await client.GetAsync($"{path}/current");
        Assert.Equal(session.Id, (await ReadAsync<CashRegisterSessionResponse>(stored, HttpStatusCode.OK)).Id);
        using var duplicate = await client.PostAsJsonAsync(path, new { openingAmount = 10m });
        await ErrorHandlingTests.AssertApiError(duplicate, 409);

        var movementsPath = $"{path}/{session.Id}/movements";
        using var empty = await client.GetAsync(movementsPath);
        Assert.Empty(await ReadAsync<List<CashRegisterMovementResponse>>(empty, HttpStatusCode.OK));

        using var withdrawal = await client.PostAsJsonAsync(movementsPath,
            new { movementTypeId = (int)CashRegisterMovementType.Withdrawal, amount = 20000m, reason = "Compra de hielo" });
        var outgoing = await ReadAsync<CashRegisterMovementResponse>(withdrawal, HttpStatusCode.Created);
        Assert.Equal((session.Id, registration.AdministratorId, 20000m, CashRegisterMovement.RecordedStatus),
            (outgoing.CashRegisterSessionId, outgoing.UserId, outgoing.Amount, outgoing.Status));

        using var income = await client.PostAsJsonAsync(movementsPath,
            new { movementTypeId = (int)CashRegisterMovementType.ManualIncome, amount = 10000m, reason = "Cambio" });
        var incoming = await ReadAsync<CashRegisterMovementResponse>(income, HttpStatusCode.Created);
        using var listed = await client.GetAsync(movementsPath);
        var movements = await ReadAsync<List<CashRegisterMovementResponse>>(listed, HttpStatusCode.OK);
        Assert.Equal(new[] { incoming.Id, outgoing.Id }, movements.Select(movement => movement.Id));

        using var withSummary = await client.GetAsync($"{path}/current");
        var summary = (await ReadAsync<CashRegisterSessionResponse>(withSummary, HttpStatusCode.OK)).Summary;
        Assert.Equal((0m, 0m, 0m, 10000m, 20000m, -10000m), (summary.TotalSold, summary.CashSales,
            summary.TransferSales, summary.ManualIncome, summary.ManualWithdrawals, summary.ExpectedCash));

        var closePath = $"{path}/{session.Id}/close";
        using var missingClosingReason = await client.PostAsJsonAsync(closePath, new { countedCash = 0m });
        await ErrorHandlingTests.AssertApiError(missingClosingReason, 400);
        using var wrongClosingReason = await client.PostAsJsonAsync(closePath,
            new { countedCash = 0m, closingReasonId = (int)CashRegisterMovementType.ManualIncome });
        await ErrorHandlingTests.AssertApiError(wrongClosingReason, 422);
        using var missingClosingNotes = await client.PostAsJsonAsync(closePath,
            new { countedCash = 0m, closingReasonId = (int)CashRegisterClosingReason.Other, notes = "  " });
        await ErrorHandlingTests.AssertApiError(missingClosingNotes, 422);

        using var closed = await client.PostAsJsonAsync(closePath,
            new { countedCash = 0m, closingReasonId = (int)CashRegisterClosingReason.Other, notes = "  Faltante  " });
        var closing = await ReadAsync<CashRegisterSessionResponse>(closed, HttpStatusCode.OK);
        Assert.Equal(CashRegisterSession.ClosedStatus, closing.Status);
        Assert.Equal(registration.AdministratorId, closing.ClosedByUserId);
        Assert.NotNull(closing.ClosedAt);
        Assert.Equal(0m, closing.CountedCash);
        Assert.Equal(10000m, closing.ClosingDifference);
        Assert.Equal((int)CashRegisterClosingReason.Other, closing.ClosingReasonId);
        Assert.Equal("Faltante", closing.Notes);
        Assert.Equal(-10000m, closing.Summary.ExpectedCash);

        var persistedClosing = await database.CashRegisterSessions.AsNoTracking().SingleAsync(item => item.Id == session.Id);
        Assert.Equal(-10000m, persistedClosing.ExpectedClosingAmount);
        Assert.Equal((int)CashRegisterClosingReason.Other, persistedClosing.ClosingReasonId);
        using var snapshot = System.Text.Json.JsonDocument.Parse(persistedClosing.ClosingSummarySnapshot!);
        Assert.Equal(-10000m, snapshot.RootElement.GetProperty("expectedCash").GetDecimal());
        current = await client.GetFromJsonAsync<ApiResponse<CashRegisterSessionResponse>>($"{path}/current");
        Assert.Null(current!.Data);
        var branchesAfterClose = await client.GetFromJsonAsync<ApiResponse<List<BranchResponse>>>("/api/v1/branches");
        Assert.Null(Assert.Single(branchesAfterClose!.Data!, branch => branch.Id == registration.BranchId)
            .OpenCashRegisterSession);
        using var repeatedClose = await client.PostAsJsonAsync(closePath,
            new { countedCash = 0m, closingReasonId = (int)CashRegisterClosingReason.EndOfShift });
        await ErrorHandlingTests.AssertApiError(repeatedClose, 409);
        using var lateMovement = await client.PostAsJsonAsync(movementsPath,
            new { movementTypeId = (int)CashRegisterMovementType.ManualIncome, amount = 10000m, reason = "Cambio" });
        await ErrorHandlingTests.AssertApiError(lateMovement, 409);

        await database.CashRegisters.Where(register => register.BranchId == northId).ExecuteDeleteAsync();
        MiPosApiFactory.SetScopeHeader(client, "X-Branch-Id", northId);
        using var foreignMovements = await client.GetAsync(movementsPath);
        await ErrorHandlingTests.AssertApiError(foreignMovements, 404);
        current = await client.GetFromJsonAsync<ApiResponse<CashRegisterSessionResponse>>($"{path}/current");
        Assert.Null(current!.Data);
        Assert.False(await database.CashRegisters.AnyAsync(register => register.BranchId == northId));

        var attempts = await Task.WhenAll(
            client.PostAsJsonAsync(path, new { openingAmount = 15000m }),
            client.PostAsJsonAsync(path, new { openingAmount = 15000m }));
        using var firstAttempt = attempts[0];
        using var secondAttempt = attempts[1];
        Assert.Single(attempts, response => response.StatusCode == HttpStatusCode.Conflict);
        var success = Assert.Single(attempts, response => response.StatusCode == HttpStatusCode.Created);
        var northSession = await ReadAsync<CashRegisterSessionResponse>(success, HttpStatusCode.Created);
        Assert.Equal(northId, northSession.BranchId);
        Assert.Equal(15000m, northSession.OpeningAmount);
        Assert.Equal(1, await database.CashRegisters.CountAsync(register => register.BranchId == northId));
        Assert.Equal(1, await database.CashRegisterSessions.CountAsync(item => item.CashRegisterId == northSession.CashRegisterId));

        using var ordinaryClose = await client.PostAsJsonAsync($"{path}/{northSession.Id}/close",
            new { countedCash = 15000m, closingReasonId = (int)CashRegisterClosingReason.EndOfShift });
        var ordinaryClosing = await ReadAsync<CashRegisterSessionResponse>(ordinaryClose, HttpStatusCode.OK);
        Assert.Equal((int)CashRegisterClosingReason.EndOfShift, ordinaryClosing.ClosingReasonId);
        Assert.Null(ordinaryClosing.Notes);
    }

    private static async Task AssertTableManagementAsync(HttpClient client, Guid businessId, Guid branchId,
        Guid northId, Guid foreignBusinessId)
    {
        const string tablesPath = "/api/v1/tables";
        MiPosApiFactory.SetScopeHeader(client, "X-Branch-Id", branchId);
        using var listed = await client.GetAsync(tablesPath);
        var tables = await ReadAsync<List<RestaurantTableResponse>>(listed, HttpStatusCode.OK);
        Assert.Equal(new[] { "Mesa 1", "Mesa 2", "Mesa 3" }, tables.Select(table => table.Name));
        Assert.All(tables, table => Assert.Equal(branchId, table.BranchId));

        var table = tables[0];
        var tablePath = $"{tablesPath}/{table.Id}";
        var request = new UpdateRestaurantTableRequest
        {
            Code = tables[1].Code,
            Name = "Mesa terraza",
            SortOrder = 4,
            IsActive = false,
            Version = table.Version
        };
        using var duplicate = await client.PutAsJsonAsync(tablePath, request);
        await ErrorHandlingTests.AssertApiError(duplicate, 409);

        request.Code = "5";
        MiPosApiFactory.SetScopeHeader(client, "X-Branch-Id", northId);
        using var wrongBranch = await client.PutAsJsonAsync(tablePath, request);
        await ErrorHandlingTests.AssertApiError(wrongBranch, 404);

        MiPosApiFactory.SetScopeHeader(client, "X-Branch-Id", branchId);
        using var updated = await client.PutAsJsonAsync(tablePath, request);
        var result = await ReadAsync<RestaurantTableResponse>(updated, HttpStatusCode.OK);
        Assert.Equal((request.Code, request.Name, request.SortOrder, false, table.Version + 1),
            (result.Code, result.Name, result.SortOrder, result.IsActive, result.Version));

        using var stale = await client.PutAsJsonAsync(tablePath, request);
        await ErrorHandlingTests.AssertApiError(stale, 409);

        using var invalidCount = await client.PostAsJsonAsync(tablesPath, new { tableCount = 0 });
        await ErrorHandlingTests.AssertApiError(invalidCount, 400);

        using var created = await client.PostAsJsonAsync(tablesPath, new { tableCount = 2 });
        var added = await ReadAsync<List<RestaurantTableResponse>>(created, HttpStatusCode.Created);
        Assert.Equal(new[] { "Mesa 6", "Mesa 7" }, added.Select(item => item.Name));
        Assert.Equal(new[] { 5, 6 }, added.Select(item => item.SortOrder));
        Assert.All(added, item =>
        {
            Assert.Equal(branchId, item.BranchId);
            Assert.True(item.IsActive);
        });

        using var relisted = await client.GetAsync(tablesPath);
        Assert.Equal(5, (await ReadAsync<List<RestaurantTableResponse>>(relisted, HttpStatusCode.OK)).Count);

        MiPosApiFactory.SetScopeHeader(client, "X-Business-Id", foreignBusinessId);
        using var foreign = await client.GetAsync(tablesPath);
        await ErrorHandlingTests.AssertApiError(foreign, 404);
        MiPosApiFactory.SetScopeHeader(client, "X-Business-Id", businessId);
        MiPosApiFactory.SetScopeHeader(client, "X-Branch-Id", null);
    }

    private static async Task AssertPosSettingsAsync(WebApplicationFactory<Program> api, HttpClient client,
        Guid branchId, Guid foreignBranchId)
    {
        var branchPath = $"/api/v1/branches/{branchId}";
        const string path = "/api/v1/pos-settings";
        using var anonymousClient = api.CreateClient();
        using var unauthorized = await anonymousClient.GetAsync(path);
        await ErrorHandlingTests.AssertApiError(unauthorized, 401);

        using var missingBranchHeader = await client.GetAsync(path);
        await ErrorHandlingTests.AssertApiError(missingBranchHeader, 400);

        MiPosApiFactory.SetScopeHeader(client, "X-Branch-Id", foreignBranchId);
        using var foreign = await client.GetAsync(path);
        MiPosApiFactory.SetScopeHeader(client, "X-Branch-Id", branchId);
        await ErrorHandlingTests.AssertApiError(foreign, 404);

        using var read = await client.GetAsync(path);
        var initial = await ReadAsync<PosSettingsResponse>(read, HttpStatusCode.OK);
        Assert.Equal(branchId, initial.BranchId);
        Assert.True(initial.UsesTables);
        Assert.True(initial.AllowDeliveryFeeOverride);
        Assert.Null(initial.DefaultDeliveryFee);

        var request = new UpdatePosSettingsRequest
        {
            DineInEnabled = false,
            UsesTables = false,
            TakeawayEnabled = true,
            DeliveryEnabled = true,
            PackagingChargeEnabled = true,
            PackagingChargeAmount = 2000.50m,
            PackagingChargeMode = "PER_ORDER",
            DefaultDeliveryFee = 3500m,
            AllowDeliveryFeeOverride = false,
            Version = initial.Version
        };
        using var update = await client.PutAsJsonAsync(path, request);
        var updated = await ReadAsync<PosSettingsResponse>(update, HttpStatusCode.OK);
        Assert.Equal(initial.Version + 1, updated.Version);
        Assert.False(updated.DineInEnabled);
        Assert.False(updated.UsesTables);
        Assert.True(updated.PackagingChargeEnabled);
        Assert.Equal(request.PackagingChargeAmount, updated.PackagingChargeAmount);
        Assert.Equal(request.PackagingChargeMode, updated.PackagingChargeMode);
        Assert.Equal(request.DefaultDeliveryFee, updated.DefaultDeliveryFee);
        Assert.False(updated.AllowDeliveryFeeOverride);

        using var persistedRead = await client.GetAsync(path);
        var persisted = await ReadAsync<PosSettingsResponse>(persistedRead, HttpStatusCode.OK);
        Assert.Equal(updated.Version, persisted.Version);
        Assert.Equal(request.DefaultDeliveryFee, persisted.DefaultDeliveryFee);
        using var branchRead = await client.GetAsync(branchPath);
        var branch = await ReadAsync<BranchResponse>(branchRead, HttpStatusCode.OK);
        Assert.False(branch.UsesTables);
        Assert.Equal("Calle 10", branch.Address);

        using var tablesDisabled = await client.PostAsJsonAsync("/api/v1/tables", new { tableCount = 1 });
        await ErrorHandlingTests.AssertApiError(tablesDisabled, 422);

        using var stale = await client.PutAsJsonAsync(path, request);
        await ErrorHandlingTests.AssertApiError(stale, 409);
        request.Version = updated.Version;
        request.PackagingChargeMode = "INVALID";
        using var invalid = await client.PutAsJsonAsync(path, request);
        await ErrorHandlingTests.AssertApiError(invalid, 400);
    }

    private static async Task AssertGeographyAsync(HttpClient client, MiPosDbContext database, BusinessResponse business,
        BranchResponse branch, BranchResponse foreignBranch)
    {
        var antioquia = await database.Typologies.SingleAsync(item => item.GroupId == 11 && item.Code == "05");
        var bogota = await database.Typologies.SingleAsync(item => item.GroupId == 11 && item.Code == "11");
        var medellin = await database.Typologies.SingleAsync(item => item.GroupId == 12 && item.Code == "05001");
        Assert.Equal(antioquia.Id, medellin.ParentId);
        Assert.Null(antioquia.ParentId);

        await database.Businesses.Where(item => item.Id == business.Id)
            .ExecuteUpdateAsync(items => items
                .SetProperty(item => item.CountryCode, "US")
                .SetProperty(item => item.CurrencyCode, "USD")
                .SetProperty(item => item.TimeZone, "UTC"));

        var businessPath = $"{BusinessesPath}/{business.Id}";
        var businessRequest = new UpdateBusinessRequest
        {
            Name = "Mercado actualizado",
            LegalName = "Mercado S.A.S.",
            TaxIdentification = "900123456",
            LogoPath = "logos/updated.svg",
            Email = "updated@example.com",
            IsActive = false
        };
        using var businessUpdate = await client.PutAsJsonAsync(businessPath, businessRequest);
        var updatedBusiness = await ReadAsync<BusinessResponse>(businessUpdate, HttpStatusCode.OK);
        Assert.Equal(business.Version + 1, updatedBusiness.Version);
        var persistedBusiness = (await client.GetFromJsonAsync<ApiResponse<BusinessResponse>>(businessPath))!.Data!;
        Assert.Equal(businessRequest.Name, persistedBusiness.Name);
        Assert.Equal(businessRequest.LegalName, persistedBusiness.LegalName);
        Assert.Equal(businessRequest.TaxIdentification, persistedBusiness.TaxIdentification);
        Assert.Equal("US", persistedBusiness.CountryCode);
        Assert.Equal("USD", persistedBusiness.CurrencyCode);
        Assert.Equal("UTC", persistedBusiness.TimeZone);
        Assert.Equal(businessRequest.LogoPath, persistedBusiness.LogoPath);
        Assert.Equal(businessRequest.Email, persistedBusiness.Email);
        Assert.False(persistedBusiness.IsActive);

        businessRequest.IsActive = true;
        businessRequest.LegalName = null;
        businessRequest.TaxIdentification = null;
        businessRequest.LogoPath = null;
        businessRequest.Email = null;
        using var clearBusiness = await client.PutAsJsonAsync(businessPath, businessRequest);
        var clearedBusiness = await ReadAsync<BusinessResponse>(clearBusiness, HttpStatusCode.OK);
        Assert.Null(clearedBusiness.LegalName);
        Assert.Null(clearedBusiness.TaxIdentification);
        Assert.Null(clearedBusiness.LogoPath);
        Assert.Null(clearedBusiness.Email);

        var filtered = await client.GetFromJsonAsync<ApiResponse<List<TypologyResponse>>>(
            $"/api/v1/typologies?groupId=12&parentId={antioquia.Id}");
        Assert.Contains(filtered!.Data!, item => item.Id == medellin.Id);
        Assert.All(filtered.Data!, item => Assert.Equal(antioquia.Id, item.ParentId));

        var branchPath = "/api/v1/branches";
        var updatePath = $"/api/v1/branches/{branch.Id}";
        var branchRequest = new UpdateBranchRequest
        {
            Name = "Sede actualizada",
            OperationModeId = (int)OperationMode.CashRegisterOnly,
            IsActive = true
        };
        foreach (var (departmentId, municipalityId) in new (int?, int?)[]
        {
            (null, medellin.Id), (bogota.Id, medellin.Id), (medellin.Id, null),
            (antioquia.Id, antioquia.Id), (int.MaxValue, null), (antioquia.Id, int.MaxValue)
        })
        {
            using var create = await client.PostAsJsonAsync(branchPath, new
                { name = "Geo", departmentId, municipalityId });
            await ErrorHandlingTests.AssertApiError(create, 422);
            branchRequest.DepartmentId = departmentId;
            branchRequest.MunicipalityId = municipalityId;
            using var update = await client.PutAsJsonAsync(updatePath, branchRequest);
            await ErrorHandlingTests.AssertApiError(update, 422);
        }

        branchRequest.DepartmentId = antioquia.Id;
        branchRequest.MunicipalityId = medellin.Id;
        using var foreignUpdate = await client.PutAsJsonAsync($"/api/v1/branches/{foreignBranch.Id}", branchRequest);
        await ErrorHandlingTests.AssertApiError(foreignUpdate, 404);
        using var created = await client.PostAsJsonAsync(branchPath,
            new { name = "Geo", departmentId = antioquia.Id, municipalityId = medellin.Id });
        var createdBranch = await ReadAsync<BranchResponse>(created, HttpStatusCode.Created);
        Assert.Equal(antioquia.Id, createdBranch.DepartmentId);
        Assert.Equal(medellin.Id, createdBranch.MunicipalityId);

        branchRequest.Address = "Calle 10";
        branchRequest.Phone = "3001234567";
        branchRequest.TimeZone = "America/Bogota";
        branchRequest.UsesTables = true;
        branchRequest.IsActive = false;
        branchRequest.OperationModeId = (int)OperationMode.CashRegisterAndWaiters;
        using var invalidMode = await client.PutAsJsonAsync(updatePath, branchRequest);
        await ErrorHandlingTests.AssertApiError(invalidMode, 422);
        await database.Typologies.Where(item => item.Id == (int)OperationMode.CashRegisterAndWaiters)
            .ExecuteUpdateAsync(items => items.SetProperty(item => item.IsActive, true));

        using var updated = await client.PutAsJsonAsync(updatePath, branchRequest);
        await ReadAsync<BranchResponse>(updated, HttpStatusCode.OK);
        var persistedBranch = (await client.GetFromJsonAsync<ApiResponse<BranchResponse>>(updatePath))!.Data!;
        Assert.Equal(branch.BusinessId, persistedBranch.BusinessId);
        Assert.Equal(branchRequest.Name, persistedBranch.Name);
        Assert.Equal(branchRequest.Address, persistedBranch.Address);
        Assert.Equal(branchRequest.Phone, persistedBranch.Phone);
        Assert.Equal(branchRequest.OperationModeId, persistedBranch.OperationModeId);
        Assert.Equal(branchRequest.TimeZone, persistedBranch.TimeZone);
        Assert.Equal(antioquia.Id, persistedBranch.DepartmentId);
        Assert.Equal(medellin.Id, persistedBranch.MunicipalityId);
        Assert.True(persistedBranch.UsesTables);
        Assert.False(persistedBranch.IsActive);

        medellin.IsActive = false;
        await database.SaveChangesAsync();
        using var inactive = await client.PutAsJsonAsync(updatePath, branchRequest);
        await ErrorHandlingTests.AssertApiError(inactive, 422);
        antioquia.IsActive = false;
        await database.SaveChangesAsync();
        branchRequest.MunicipalityId = null;
        using var inactiveDepartment = await client.PutAsJsonAsync(updatePath, branchRequest);
        await ErrorHandlingTests.AssertApiError(inactiveDepartment, 422);

        branchRequest.Address = null;
        branchRequest.Phone = null;
        branchRequest.DepartmentId = null;
        branchRequest.TimeZone = null;
        branchRequest.OperationModeId = null;
        using var clearBranch = await client.PutAsJsonAsync(updatePath, branchRequest);
        var clearedBranch = await ReadAsync<BranchResponse>(clearBranch, HttpStatusCode.OK);
        Assert.Null(clearedBranch.Address);
        Assert.Null(clearedBranch.Phone);
        Assert.Null(clearedBranch.DepartmentId);
        Assert.Null(clearedBranch.MunicipalityId);
        Assert.Equal(persistedBusiness.TimeZone, clearedBranch.TimeZone);
        Assert.Equal((int)OperationMode.CashRegisterOnly, clearedBranch.OperationModeId);
    }

    private static void AssertDefaultPosSettings(Branch branch)
    {
        Assert.True(branch.DineInEnabled);
        Assert.True(branch.TakeawayEnabled);
        Assert.True(branch.DeliveryEnabled);
        Assert.False(branch.PackagingChargeEnabled);
        Assert.Null(branch.PackagingChargeAmount);
        Assert.Equal("PER_TAKEAWAY_UNIT", branch.PackagingChargeMode);
        Assert.Null(branch.DefaultDeliveryFee);
        Assert.True(branch.AllowDeliveryFeeOverride);
    }

    private static CreateBusinessRequest NewBusiness(string suffix = "market") =>
        new()
        {
            Name = "Mercado",
            Branches = [new InitialBranchRequest { Name = "Sede inicial" }],
            Administrator = new InitialAdministratorRequest
            {
                Username = $"admin@{suffix}", FirstName = "Ana", LastName = "Gómez", Email = $"admin-{suffix}@example.com",
                Password = Convert.ToHexString(RandomNumberGenerator.GetBytes(20))
            }
        };

    private static CreateBranchRequest NewBranch(int? operationModeId = null, string? timeZone = null) =>
        new()
        {
            Name = "Principal",
            OperationModeId = operationModeId,
            TimeZone = timeZone
        };

    private static async Task<(CreateBusinessResponse Registration, BusinessResponse Business)> RegisterBusinessAsync(
        HttpClient client, CreateBusinessRequest request)
    {
        using var response = await client.PostAsJsonAsync(BusinessesPath, request);
        var registration = await ReadAsync<CreateBusinessResponse>(response, HttpStatusCode.Created);
        Assert.NotNull(response.Headers.Location);
        Assert.Equal($"{BusinessesPath}/{registration.BusinessId}", response.Headers.Location.AbsolutePath);
        await UserAdministrationTests.AuthorizeAsync(client, request.Administrator.Username, request.Administrator.Password);
        using var detail = await client.GetAsync(response.Headers.Location);
        return (registration, await ReadAsync<BusinessResponse>(detail, HttpStatusCode.OK));
    }

    private static async Task<T> CreateAsync<T>(HttpClient client, string path, object request, string detailsPath)
    {
        using var response = await client.PostAsJsonAsync(path, request);
        var data = await ReadAsync<T>(response, HttpStatusCode.Created);
        Assert.NotNull(response.Headers.Location);
        Assert.StartsWith($"{detailsPath}/", response.Headers.Location.AbsolutePath);
        using var detail = await client.GetAsync(response.Headers.Location);
        await ReadAsync<T>(detail, HttpStatusCode.OK);
        return data;
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response, HttpStatusCode status)
    {
        Assert.Equal(status, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<ApiResponse<T>>();
        Assert.Null(payload!.Error);
        return Assert.IsType<T>(payload.Data);
    }

    private sealed class PostgresFactAttribute : FactAttribute
    {
        public PostgresFactAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TestConnectionVariable)))
            {
                Skip = $"Set {TestConnectionVariable} to a disposable empty mipos_test_ database.";
            }
        }
    }
}
