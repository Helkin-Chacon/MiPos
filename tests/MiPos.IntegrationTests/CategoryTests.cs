using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using MiPos.Api.Responses;
using MiPos.Application.Catalog.Responses;
using MiPos.Domain.Entities.Organization;
using MiPos.Infrastructure.Persistence;
using Npgsql;

namespace MiPos.IntegrationTests;

public class CategoryTests(MiPosApiFactory factory) : IClassFixture<MiPosApiFactory>
{
    private const string TestConnectionVariable = "MIPOS_CATEGORIES_TEST_CONNECTION";
    private const string CategoriesPath = "/api/v1/categories";

    [Fact]
    public async Task CategoryRequestsRequireAuthenticationAndValidFields()
    {
        using var anonymous = factory.CreateClient();
        using var unauthorized = await anonymous.GetAsync(CategoriesPath);
        await ErrorHandlingTests.AssertApiError(unauthorized, 401);

        using var client = MiPosApiFactory.CreateAuthenticatedClient(factory);
        using var invalidCreate = await client.PostAsJsonAsync(CategoriesPath, new { code = " ", name = "Bebidas" });
        await ErrorHandlingTests.AssertApiError(invalidCreate, 400);

        using var invalidUpdate = await client.PutAsJsonAsync($"{CategoriesPath}/{Guid.NewGuid()}",
            new { code = "BEBIDAS", name = "Bebidas", sortOrder = 0 });
        await ErrorHandlingTests.AssertApiError(invalidUpdate, 400);
    }

    [PostgresFact]
    public async Task CategoriesCanBeManagedAndAreIsolatedByBusiness()
    {
        var connection = Environment.GetEnvironmentVariable(TestConnectionVariable)!;
        Assert.StartsWith("mipos_test_", new NpgsqlConnectionStringBuilder(connection).Database);
        var options = new DbContextOptionsBuilder<MiPosDbContext>().UseNpgsql(connection).Options;
        await using var dbContext = new MiPosDbContext(options);
        await dbContext.Database.MigrateAsync();
        var business = NewBusiness();
        var otherBusiness = NewBusiness();
        dbContext.Businesses.AddRange(business, otherBusiness);
        await dbContext.SaveChangesAsync();

        using var api = factory.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, config) =>
            config.AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:DefaultConnection"] = connection })));
        using var client = api.CreateClient();
        MiPosApiFactory.Authorize(api, client, business.Id);
        using var otherClient = api.CreateClient();
        MiPosApiFactory.Authorize(api, otherClient, otherBusiness.Id);

        using var created = await client.PostAsJsonAsync(CategoriesPath,
            new { code = " bebidas ", name = " Bebidas ", description = "Frías", sortOrder = 2 });
        var drinks = await ReadAsync<CategoryResponse>(created, HttpStatusCode.Created);
        Assert.Equal(business.Id, drinks.BusinessId);
        Assert.Equal("BEBIDAS", drinks.Code);
        Assert.Equal("Bebidas", drinks.Name);
        Assert.True(drinks.IsActive);
        Assert.NotNull(created.Headers.Location);
        var detailsPath = $"{CategoriesPath}/{drinks.Id}";
        Assert.Equal(detailsPath, created.Headers.Location.AbsolutePath);

        using var detail = await client.GetAsync(created.Headers.Location);
        Assert.Equal(drinks.Id, (await ReadAsync<CategoryResponse>(detail, HttpStatusCode.OK)).Id);

        using var duplicate = await client.PostAsJsonAsync(CategoriesPath, new { code = "BEBIDAS", name = "Gaseosas" });
        await ErrorHandlingTests.AssertApiError(duplicate, 409);

        using var createdFood = await client.PostAsJsonAsync(CategoriesPath,
            new { code = "COMIDAS", name = "Comidas" });
        var food = await ReadAsync<CategoryResponse>(createdFood, HttpStatusCode.Created);
        using var list = await client.GetAsync(CategoriesPath);
        Assert.Equal(new[] { food.Id, drinks.Id },
            (await ReadAsync<List<CategoryResponse>>(list, HttpStatusCode.OK)).Select(category => category.Id));

        using var update = await client.PutAsJsonAsync(detailsPath,
            new { code = "BEBIDAS", name = "Bebidas frías", sortOrder = 1, isActive = false });
        var inactive = await ReadAsync<CategoryResponse>(update, HttpStatusCode.OK);
        Assert.Equal("Bebidas frías", inactive.Name);
        Assert.Equal(1, inactive.SortOrder);
        Assert.Null(inactive.Description);
        Assert.False(inactive.IsActive);

        using var activeList = await client.GetAsync($"{CategoriesPath}?isActive=true");
        Assert.Equal(food.Id, Assert.Single(await ReadAsync<List<CategoryResponse>>(activeList, HttpStatusCode.OK)).Id);
        using var inactiveList = await client.GetAsync($"{CategoriesPath}?isActive=false");
        Assert.Equal(drinks.Id, Assert.Single(await ReadAsync<List<CategoryResponse>>(inactiveList, HttpStatusCode.OK)).Id);

        using var reactivated = await client.PutAsJsonAsync(detailsPath,
            new { code = "BEBIDAS", name = "Bebidas frías", sortOrder = 1, isActive = true });
        Assert.True((await ReadAsync<CategoryResponse>(reactivated, HttpStatusCode.OK)).IsActive);

        using var otherCreated = await otherClient.PostAsJsonAsync(CategoriesPath, new { code = "BEBIDAS", name = "Bebidas" });
        var otherDrinks = await ReadAsync<CategoryResponse>(otherCreated, HttpStatusCode.Created);
        using var otherList = await otherClient.GetAsync(CategoriesPath);
        Assert.Equal(otherDrinks.Id, Assert.Single(await ReadAsync<List<CategoryResponse>>(otherList, HttpStatusCode.OK)).Id);
        using var hidden = await otherClient.GetAsync(detailsPath);
        await ErrorHandlingTests.AssertApiError(hidden, 404);
        using var forbiddenUpdate = await otherClient.PutAsJsonAsync(detailsPath,
            new { code = "BEBIDAS", name = "Otro negocio", sortOrder = 0, isActive = true });
        await ErrorHandlingTests.AssertApiError(forbiddenUpdate, 404);
    }

    private static Business NewBusiness() => new()
    {
        Id = Guid.NewGuid(),
        Name = "MiPos Test",
        CountryCode = "CO",
        CurrencyCode = "COP",
        TimeZone = "America/Bogota"
    };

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
                Skip = $"Set {TestConnectionVariable} to a disposable mipos_test_ database.";
            }
        }
    }
}
