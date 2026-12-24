using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using MiPos.Api.Responses;
using MiPos.Application.CashRegisters.Responses;
using MiPos.Application.Catalog.Requests;
using MiPos.Application.Catalog.Responses;
using MiPos.Application.Common.Responses;
using MiPos.Application.Inventory.Responses;
using MiPos.Application.Orders.Responses;
using MiPos.Application.Organization.Requests;
using MiPos.Application.Organization.Responses;
using MiPos.Application.Payments.Responses;
using MiPos.Application.RestaurantTables.Responses;
using MiPos.Domain.Constants.Catalog;
using MiPos.Domain.Constants.Identity;
using MiPos.Domain.Entities.Organization;
using MiPos.Domain.Enums.Organization;
using MiPos.Domain.Enums.Typologies;
using MiPos.Infrastructure.Persistence;
using Npgsql;

namespace MiPos.IntegrationTests;

public class ProductTests(MiPosApiFactory factory) : IClassFixture<MiPosApiFactory>
{
    private const string ConnectionVariable = "MIPOS_PRODUCTS_TEST_CONNECTION";
    private const string ProductsPath = "/api/v1/products";

    [Fact]
    public async Task ProductsRequireAuthenticationBusinessHeaderAndValidPagination()
    {
        using var anonymous = factory.CreateClient();
        using var unauthorized = await anonymous.GetAsync(ProductsPath);
        await ErrorHandlingTests.AssertApiError(unauthorized, 401);

        using var client = MiPosApiFactory.CreateAuthenticatedClient(factory);
        using var missingBusiness = await client.GetAsync(ProductsPath);
        await ErrorHandlingTests.AssertApiError(missingBusiness, 400);

        using var invalidBusinessRequest = new HttpRequestMessage(HttpMethod.Get, ProductsPath);
        invalidBusinessRequest.Headers.Add("X-Business-Id", "invalid");
        using var invalidBusiness = await client.SendAsync(invalidBusinessRequest);
        await ErrorHandlingTests.AssertApiError(invalidBusiness, 400);

        MiPosApiFactory.SetScopeHeader(client, "X-Business-Id", Guid.NewGuid());
        using var invalidPage = await client.GetAsync($"{ProductsPath}?page=0&pageSize=101");
        await ErrorHandlingTests.AssertApiError(invalidPage, 400);
    }

    [Theory]
    [InlineData("POST", "/api/v1/products")]
    [InlineData("PUT", "/api/v1/products/00000000-0000-0000-0000-000000000001")]
    [InlineData("POST", "/api/v1/combos")]
    [InlineData("PUT", "/api/v1/combos/00000000-0000-0000-0000-000000000001")]
    public async Task CatalogWritesRequireCatalogAccess(string method, string path)
    {
        using var client = MiPosApiFactory.CreateAuthenticatedClient(factory);
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        using var response = await client.SendAsync(request);
        await ErrorHandlingTests.AssertApiError(response, 403);
    }

    [PostgresFact]
    public async Task ProductCatalogStoresPricesInTheBusinessSelectedByTheHeader()
    {
        var connection = Environment.GetEnvironmentVariable(ConnectionVariable)!;
        Assert.StartsWith("mipos_test_", new NpgsqlConnectionStringBuilder(connection).Database);
        var options = new DbContextOptionsBuilder<MiPosDbContext>().UseNpgsql(connection).Options;
        await using var dbContext = new MiPosDbContext(options);
        await dbContext.Database.MigrateAsync();
        var business = NewBusiness("Café");
        var otherBusiness = NewBusiness("Otro café");
        dbContext.Businesses.AddRange(business, otherBusiness);
        await dbContext.SaveChangesAsync();

        using var api = factory.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, config) =>
            config.AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:DefaultConnection"] = connection })));
        using var client = api.CreateClient();
        MiPosApiFactory.Authorize(api, client, business.Id, PermissionCodes.CatalogAccess);
        MiPosApiFactory.SetScopeHeader(client, "X-Business-Id", business.Id);
        using var otherClient = api.CreateClient();
        MiPosApiFactory.Authorize(api, otherClient, otherBusiness.Id, PermissionCodes.CatalogAccess);
        MiPosApiFactory.SetScopeHeader(otherClient, "X-Business-Id", otherBusiness.Id);
        using var retiredComboType = await client.GetAsync("/api/v1/typologies/14");
        await ErrorHandlingTests.AssertApiError(retiredComboType, 404);

        using var categoryCreated = await client.PostAsJsonAsync("/api/v1/categories", new { code = "BEBIDAS", name = "Bebidas" });
        var category = await ReadAsync<CategoryResponse>(categoryCreated, HttpStatusCode.Created);

        var invalid = NewProduct(category.Id, "Producto inválido");
        invalid.UnitOfMeasureId = (int)ProductType.Product;
        using var wrongGroup = await client.PostAsJsonAsync(ProductsPath, invalid);
        await ErrorHandlingTests.AssertApiError(wrongGroup, 422);

        invalid.UnitOfMeasureId = (int)UnitOfMeasure.Unit;
        invalid.ProductTypeId = 14;
        using var unsupportedType = await client.PostAsJsonAsync(ProductsPath, invalid);
        await ErrorHandlingTests.AssertApiError(unsupportedType, 422);

        invalid.ProductTypeId = (int)ProductType.Product;
        invalid.Price = 0.00001m;
        using var invalidPrice = await client.PostAsJsonAsync(ProductsPath, invalid);
        await ErrorHandlingTests.AssertApiError(invalidPrice, 422);

        using var foreignCategory = await otherClient.PostAsJsonAsync(ProductsPath, NewProduct(category.Id, "Café"));
        await ErrorHandlingTests.AssertApiError(foreignCategory, 422);
        Assert.False(await dbContext.Products.AnyAsync());

        const string tinyPng = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=";
        using var created = await client.PostAsJsonAsync(ProductsPath, new
        {
            name = " Café ",
            categoryId = category.Id,
            unitOfMeasureId = (int)UnitOfMeasure.Unit,
            barcode = "00123",
            price = 5000m,
            imageBase64 = tinyPng
        });
        var coffee = await ReadAsync<ProductResponse>(created, HttpStatusCode.Created);
        using var secondCreated = await client.PostAsJsonAsync(ProductsPath, NewProduct(category.Id, "Té"));
        var tea = await ReadAsync<ProductResponse>(secondCreated, HttpStatusCode.Created);

        Assert.True(coffee.HasImage);
        Assert.False(tea.HasImage);
        Assert.StartsWith("data:image/png;base64,", await dbContext.Products.Where(product => product.Id == coffee.Id)
            .Select(product => product.ImagePath).SingleAsync());

        using var imagesResponse = await client.PostAsJsonAsync($"{ProductsPath}/images", new
        {
            productIds = new[] { coffee.Id, tea.Id }
        });
        var images = await ReadAsync<List<ProductImageResponse>>(imagesResponse, HttpStatusCode.OK);
        var image = Assert.Single(images);
        Assert.Equal(coffee.Id, image.ProductId);
        Assert.Equal($"data:image/png;base64,{tinyPng}", image.ImageBase64);

        using var invalidImage = await client.PutAsJsonAsync($"{ProductsPath}/{coffee.Id}", new UpdateProductRequest
        {
            Name = coffee.Name,
            Barcode = coffee.Barcode,
            CategoryId = category.Id,
            ProductTypeId = (int)ProductType.Product,
            UnitOfMeasureId = (int)UnitOfMeasure.Unit,
            Price = 5000m,
            IsActive = true,
            ImageBase64 = "no-es-una-imagen"
        });
        await ErrorHandlingTests.AssertApiError(invalidImage, 422);

        using var largeImage = await client.PutAsJsonAsync($"{ProductsPath}/{coffee.Id}", new UpdateProductRequest
        {
            Name = coffee.Name,
            Barcode = coffee.Barcode,
            CategoryId = category.Id,
            ProductTypeId = (int)ProductType.Product,
            UnitOfMeasureId = (int)UnitOfMeasure.Unit,
            Price = 5000m,
            IsActive = true,
            ImageBase64 = Convert.ToBase64String(new byte[(2 * 1024 * 1024) + 1])
        });
        await ErrorHandlingTests.AssertApiError(largeImage, 422);

        Assert.Equal("Café", coffee.Name);
        Assert.Equal((int)ProductType.Product, coffee.ProductTypeId);
        Assert.Equal("00123", coffee.Barcode);
        Assert.Equal(5000m, coffee.Price);
        Assert.Equal("COP", coffee.CurrencyCode);
        Assert.Equal(category.Id, coffee.CategoryId);
        Assert.NotEqual(coffee.Id, tea.Id);
        Assert.Equal(5000m, await dbContext.Products.Where(product => product.Id == coffee.Id)
            .Select(product => product.Price).SingleAsync());

        using var duplicateBarcode = await client.PostAsJsonAsync(ProductsPath, NewProduct(category.Id, "Zumo", "00123"));
        await ErrorHandlingTests.AssertApiError(duplicateBarcode, 409);

        var detailsPath = $"{ProductsPath}/{coffee.Id}";
        using var detail = await client.GetAsync(detailsPath);
        Assert.Equal(coffee.Id, (await ReadAsync<ProductResponse>(detail, HttpStatusCode.OK)).Id);
        var barcodePath = $"{ProductsPath}/by-barcode";
        using var byBarcode = await client.GetAsync($"{barcodePath}?barcode=00123");
        Assert.Equal(coffee.Id, (await ReadAsync<ProductResponse>(byBarcode, HttpStatusCode.OK)).Id);
        using var differentBarcode = await client.GetAsync($"{barcodePath}?barcode=123");
        await ErrorHandlingTests.AssertApiError(differentBarcode, 404);
        using var foreignBarcode = await otherClient.GetAsync($"{barcodePath}?barcode=00123");
        await ErrorHandlingTests.AssertApiError(foreignBarcode, 404);

        MiPosApiFactory.SetScopeHeader(otherClient, "X-Business-Id", business.Id);
        using var headerSelectedBarcode = await otherClient.GetAsync($"{barcodePath}?barcode=00123");
        Assert.Equal(coffee.Id, (await ReadAsync<ProductResponse>(headerSelectedBarcode, HttpStatusCode.OK)).Id);
        MiPosApiFactory.SetScopeHeader(otherClient, "X-Business-Id", otherBusiness.Id);
        using var missingBarcode = await client.GetAsync(barcodePath);
        await ErrorHandlingTests.AssertApiError(missingBarcode, 400);
        using var filtered = await client.GetAsync($"{ProductsPath}?search=caf&categoryId={category.Id}&isActive=true&pageSize=1");
        var page = await ReadAsync<PagedResponse<ProductResponse>>(filtered, HttpStatusCode.OK);
        Assert.Equal(1, page.TotalCount);
        Assert.Equal(coffee.Id, Assert.Single(page.Items).Id);

        using var update = await client.PutAsJsonAsync(detailsPath, new UpdateProductRequest
        {
            Name = "Café americano",
            Barcode = coffee.Barcode,
            CategoryId = category.Id,
            ProductTypeId = (int)ProductType.Product,
            UnitOfMeasureId = (int)UnitOfMeasure.Unit,
            Price = 5500m,
            IsActive = false
        });
        var inactive = await ReadAsync<ProductResponse>(update, HttpStatusCode.OK);
        Assert.Equal(5500m, inactive.Price);
        Assert.False(inactive.IsActive);
        Assert.True(inactive.HasImage);
        Assert.Equal(5500m, await dbContext.Products.Where(product => product.Id == coffee.Id)
            .Select(product => product.Price).SingleAsync());

        using var otherDetail = await otherClient.GetAsync(detailsPath);
        await ErrorHandlingTests.AssertApiError(otherDetail, 404);
        using var otherList = await otherClient.GetAsync(ProductsPath);
        Assert.Empty((await ReadAsync<PagedResponse<ProductResponse>>(otherList, HttpStatusCode.OK)).Items);

        using var supplyCreated = await otherClient.PostAsJsonAsync(ProductsPath, new CreateProductRequest
        {
            Name = "Café en grano",
            ProductTypeId = (int)ProductType.Product,
            UnitOfMeasureId = (int)UnitOfMeasure.Kg,
            IsSellable = false
        });
        var supply = await ReadAsync<ProductResponse>(supplyCreated, HttpStatusCode.Created);
        Assert.Null(supply.CategoryId);
        Assert.Null(supply.Price);
        Assert.False(supply.IsSellable);

        const string combosPath = "/api/v1/combos";
        var comboRequest = new CreateComboRequest
        {
            Name = "Dúo de bebidas",
            Price = 9000m,
            Components = [new() { ProductId = tea.Id, Quantity = 1 }, new() { ProductId = coffee.Id, Quantity = 2 }]
        };
        using var createdCombo = await client.PostAsJsonAsync(combosPath, comboRequest);
        var combo = await ReadAsync<ComboResponse>(createdCombo, HttpStatusCode.Created);
        Assert.Equal((int)ProductType.Product, combo.Product.ProductTypeId);
        var comboCategory = await dbContext.Categories.AsNoTracking().SingleAsync(item =>
            item.BusinessId == business.Id && item.Code == CategoryCodes.Combos);
        Assert.Equal("Combos", comboCategory.Name);
        Assert.Equal(comboCategory.Id, combo.Product.CategoryId);

        using var regularProductInCombos = await client.PostAsJsonAsync(ProductsPath,
            NewProduct(comboCategory.Id, "Producto sin componentes"));
        await ErrorHandlingTests.AssertApiError(regularProductInCombos, 422);

        using var reservedCategoryUpdate = await client.PutAsJsonAsync($"/api/v1/categories/{comboCategory.Id}",
            new { code = "OTROS", name = "Otros", sortOrder = 0, isActive = true });
        await ErrorHandlingTests.AssertApiError(reservedCategoryUpdate, 422);
        Assert.Equal(9000m, combo.Product.Price);
        Assert.Collection(combo.Components,
            item => Assert.Equal((tea.Id, 1m), (item.ProductId, item.Quantity)),
            item => Assert.Equal((coffee.Id, 2m), (item.ProductId, item.Quantity)));
        Assert.NotNull(createdCombo.Headers.Location);
        Assert.Equal($"{combosPath}/{combo.Product.Id}", createdCombo.Headers.Location.AbsolutePath);

        using var comboList = await client.GetAsync($"{combosPath}?isActive=true&pageSize=1");
        var comboPage = await ReadAsync<PagedResponse<ProductResponse>>(comboList, HttpStatusCode.OK);
        Assert.Equal(1, comboPage.TotalCount);
        Assert.Equal(combo.Product.Id, Assert.Single(comboPage.Items).Id);
        using var foreignComboList = await otherClient.GetAsync(combosPath);
        Assert.Empty((await ReadAsync<PagedResponse<ProductResponse>>(foreignComboList, HttpStatusCode.OK)).Items);

        using var comboDetail = await client.GetAsync(createdCombo.Headers.Location);
        Assert.Equal(2, (await ReadAsync<ComboResponse>(comboDetail, HttpStatusCode.OK)).Components.Count);
        using var otherComboDetail = await otherClient.GetAsync(createdCombo.Headers.Location);
        await ErrorHandlingTests.AssertApiError(otherComboDetail, 404);

        comboRequest.Components = [new() { ProductId = coffee.Id, Quantity = 0 }];
        using var invalidQuantity = await client.PostAsJsonAsync(combosPath, comboRequest);
        await ErrorHandlingTests.AssertApiError(invalidQuantity, 422);
        comboRequest.Components = [new() { ProductId = coffee.Id, Quantity = 1 }, new() { ProductId = coffee.Id, Quantity = 2 }];
        using var duplicateComponent = await client.PostAsJsonAsync(combosPath, comboRequest);
        await ErrorHandlingTests.AssertApiError(duplicateComponent, 422);
        comboRequest.Components = [new() { ProductId = supply.Id, Quantity = 1 }];
        using var foreignComponent = await client.PostAsJsonAsync(combosPath, comboRequest);
        await ErrorHandlingTests.AssertApiError(foreignComponent, 422);
        comboRequest.Components = [new() { ProductId = combo.Product.Id, Quantity = 1 }];
        using var nestedCombo = await client.PostAsJsonAsync(combosPath, comboRequest);
        await ErrorHandlingTests.AssertApiError(nestedCombo, 422);
        Assert.Equal(1, await dbContext.Products.CountAsync(product =>
            product.BusinessId == business.Id && product.CategoryId == comboCategory.Id));

        var comboPath = $"{combosPath}/{combo.Product.Id}";
        var comboUpdate = new UpdateComboRequest
        {
            Name = combo.Product.Name,
            Price = 10000m,
            IsActive = false,
            Components = [new() { ProductId = coffee.Id, Quantity = 3 }]
        };
        using var foreignUpdate = await otherClient.PutAsJsonAsync(comboPath, comboUpdate);
        await ErrorHandlingTests.AssertApiError(foreignUpdate, 404);
        using var disabledCombo = await client.PutAsJsonAsync(comboPath, comboUpdate);
        var changedCombo = await ReadAsync<ComboResponse>(disabledCombo, HttpStatusCode.OK);
        Assert.False(changedCombo.Product.IsActive);
        Assert.Equal(10000m, changedCombo.Product.Price);
        Assert.Equal(comboCategory.Id, changedCombo.Product.CategoryId);
        var remainingComponent = Assert.Single(changedCombo.Components);
        Assert.Equal((coffee.Id, 3m), (remainingComponent.ProductId, remainingComponent.Quantity));

        comboUpdate.Components.Add(new() { ProductId = combo.Product.Id, Quantity = 1 });
        using var invalidComboUpdate = await client.PutAsJsonAsync(comboPath, comboUpdate);
        await ErrorHandlingTests.AssertApiError(invalidComboUpdate, 422);
        using var persistedCombo = await client.GetAsync(comboPath);
        Assert.Equal(coffee.Id, Assert.Single(
            (await ReadAsync<ComboResponse>(persistedCombo, HttpStatusCode.OK)).Components).ProductId);

        comboUpdate.Components = [new() { ProductId = tea.Id, Quantity = 2 }, new() { ProductId = coffee.Id, Quantity = 1 }];
        comboUpdate.IsActive = true;
        using var reactivatedCombo = await client.PutAsJsonAsync(comboPath, comboUpdate);
        var activeCombo = await ReadAsync<ComboResponse>(reactivatedCombo, HttpStatusCode.OK);
        Assert.True(activeCombo.Product.IsActive);
        Assert.Equal(new[] { tea.Id, coffee.Id }, activeCombo.Components.Select(item => item.ProductId));
    }

    [PostgresFact]
    public async Task ProductInventoryTracksAndAdjustsStockIndependentlyInEachBranch()
    {
        var connection = Environment.GetEnvironmentVariable(ConnectionVariable)!;
        Assert.StartsWith("mipos_test_", new NpgsqlConnectionStringBuilder(connection).Database);
        var options = new DbContextOptionsBuilder<MiPosDbContext>().UseNpgsql(connection).Options;
        await using var dbContext = new MiPosDbContext(options);
        await dbContext.Database.MigrateAsync();

        var administrator = new InitialAdministratorRequest
        {
            Username = $"inventory_{Guid.NewGuid():N}",
            Password = Guid.NewGuid().ToString("N"),
            FirstName = "Ana",
            LastName = "Ruiz",
            Email = "inventario@example.test"
        };
        var registration = await MiPosApiFactory.CreateBusinessService(dbContext).CreateBusinessAsync(
            new CreateBusinessRequest
            {
                Name = "Prueba de inventario",
                InventoryMode = InventoryMode.PerBranch,
                Branches = [new InitialBranchRequest { Name = "Centro" }],
                Administrator = administrator
            }, CancellationToken.None);

        using var api = factory.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, config) =>
            config.AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:DefaultConnection"] = connection })));
        using var client = api.CreateClient();
        await UserAdministrationTests.AuthorizeAsync(client, administrator.Username, administrator.Password);

        using var branchCreated = await client.PostAsJsonAsync("/api/v1/branches", new
        {
            name = "Norte"
        });
        var north = await ReadAsync<BranchResponse>(branchCreated, HttpStatusCode.Created);
        var request = new CreateProductRequest
        {
            Name = "Café de inventario",
            UnitOfMeasureId = (int)UnitOfMeasure.Unit,
            IsSellable = false,
            TracksInventory = true
        };
        using var missingBranch = await client.PostAsJsonAsync(ProductsPath, request);
        await ErrorHandlingTests.AssertApiError(missingBranch, 422);

        MiPosApiFactory.SetScopeHeader(client, "X-Branch-Id", registration.BranchId);
        using var missingQuantity = await client.PostAsJsonAsync(ProductsPath, request);
        await ErrorHandlingTests.AssertApiError(missingQuantity, 422);
        Assert.False(await dbContext.Products.AnyAsync(item => item.BusinessId == registration.BusinessId));

        request.InventoryQuantity = 20;
        using var created = await client.PostAsJsonAsync(ProductsPath, request);
        var product = await ReadAsync<ProductResponse>(created, HttpStatusCode.Created);
        Assert.True(product.TracksInventory);
        Assert.Equal(20m, product.InventoryQuantity);
        var productPath = $"{ProductsPath}/{product.Id}";
        var movementsPath = $"/api/v1/inventory/{product.Id}/movements";

        MiPosApiFactory.SetScopeHeader(client, "X-Branch-Id", north.Id);
        using var unconfigured = await client.GetAsync(productPath);
        var unconfiguredStock = await ReadAsync<ProductResponse>(unconfigured, HttpStatusCode.OK);
        Assert.False(unconfiguredStock.TracksInventory);
        Assert.Null(unconfiguredStock.InventoryQuantity);

        var update = new UpdateProductRequest
        {
            Name = product.Name,
            UnitOfMeasureId = (int)UnitOfMeasure.Unit,
            IsSellable = false,
            IsActive = true,
            TracksInventory = true,
            InventoryQuantity = 8
        };
        using var configured = await client.PutAsJsonAsync(productPath, update);
        Assert.Equal(8m, (await ReadAsync<ProductResponse>(configured, HttpStatusCode.OK)).InventoryQuantity);

        update.TracksInventory = false;
        update.InventoryQuantity = null;
        using var disabled = await client.PutAsJsonAsync(productPath, update);
        var disabledStock = await ReadAsync<ProductResponse>(disabled, HttpStatusCode.OK);
        Assert.False(disabledStock.TracksInventory);
        Assert.Equal(8m, disabledStock.InventoryQuantity);
        using var disabledMovement = await client.PostAsJsonAsync(movementsPath,
            new { movementTypeId = (int)InventoryMovementType.Outbound, quantity = 1 });
        await ErrorHandlingTests.AssertApiError(disabledMovement, 422);

        update.TracksInventory = true;
        using var enabled = await client.PutAsJsonAsync(productPath, update);
        Assert.Equal(8m, (await ReadAsync<ProductResponse>(enabled, HttpStatusCode.OK)).InventoryQuantity);

        MiPosApiFactory.SetScopeHeader(client, "X-Branch-Id", registration.BranchId);
        using var unchanged = await client.GetAsync(productPath);
        Assert.Equal(20m, (await ReadAsync<ProductResponse>(unchanged, HttpStatusCode.OK)).InventoryQuantity);

        update.TracksInventory = null;
        update.InventoryQuantity = 15;
        using var adjusted = await client.PutAsJsonAsync(productPath, update);
        Assert.Equal(15m, (await ReadAsync<ProductResponse>(adjusted, HttpStatusCode.OK)).InventoryQuantity);
        using var invalidOutbound = await client.PostAsJsonAsync(movementsPath,
            new { movementTypeId = (int)InventoryMovementType.Outbound, quantity = 16 });
        await ErrorHandlingTests.AssertApiError(invalidOutbound, 422);
        using var inbound = await client.PostAsJsonAsync(movementsPath,
            new { movementTypeId = (int)InventoryMovementType.Inbound, quantity = 2 });
        var entry = await ReadAsync<InventoryMovementResponse>(inbound, HttpStatusCode.Created);
        Assert.Equal(17m, entry.ResultingQuantity);

        using var balances = await client.GetAsync("/api/v1/inventory");
        var balance = Assert.Single((await ReadAsync<PagedResponse<InventoryProductResponse>>(balances, HttpStatusCode.OK)).Items);
        Assert.Equal(17m, balance.CurrentQuantity);

        using var history = await client.GetAsync(movementsPath);
        var movements = (await ReadAsync<PagedResponse<InventoryMovementResponse>>(history, HttpStatusCode.OK)).Items;
        Assert.Collection(movements,
            item => Assert.Equal((15m, 2m, 17m), (item.PreviousQuantity, item.QuantityDelta, item.ResultingQuantity)),
            item => Assert.Equal((20m, -5m, 15m), (item.PreviousQuantity, item.QuantityDelta, item.ResultingQuantity)),
            item => Assert.Equal((0m, 20m, 20m), (item.PreviousQuantity, item.QuantityDelta, item.ResultingQuantity)));
        Assert.All(movements, item => Assert.Equal(registration.AdministratorId, item.UserId));

        MiPosApiFactory.SetScopeHeader(client, "X-Branch-Id", north.Id);
        using var northInventory = await client.GetAsync(productPath);
        Assert.Equal(8m, (await ReadAsync<ProductResponse>(northInventory, HttpStatusCode.OK)).InventoryQuantity);
    }

    [PostgresFact]
    public async Task BranchesShareOneBalanceAndKeepSeparatePrices()
    {
        var connection = Environment.GetEnvironmentVariable(ConnectionVariable)!;
        Assert.StartsWith("mipos_test_", new NpgsqlConnectionStringBuilder(connection).Database);
        var options = new DbContextOptionsBuilder<MiPosDbContext>().UseNpgsql(connection).Options;
        await using var dbContext = new MiPosDbContext(options);
        await dbContext.Database.MigrateAsync();

        var administrator = new InitialAdministratorRequest
        {
            Username = $"shared_stock_{Guid.NewGuid():N}",
            Password = Guid.NewGuid().ToString("N"),
            FirstName = "Ana",
            LastName = "Ruiz",
            Email = "inventario@example.test"
        };
        var registration = await MiPosApiFactory.CreateBusinessService(dbContext).CreateBusinessAsync(
            new CreateBusinessRequest
            {
                Name = "Prueba de saldo compartido",
                InventoryMode = InventoryMode.Shared,
                PriceMode = PriceMode.PerBranch,
                Branches = [new InitialBranchRequest { Name = "Centro" }],
                Administrator = administrator
            }, CancellationToken.None);

        using var api = factory.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, config) =>
            config.AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:DefaultConnection"] = connection })));
        using var client = api.CreateClient();
        await UserAdministrationTests.AuthorizeAsync(client, administrator.Username, administrator.Password);

        using var categoryCreated = await client.PostAsJsonAsync("/api/v1/categories", new { code = "CAFES", name = "Cafés" });
        var category = await ReadAsync<CategoryResponse>(categoryCreated, HttpStatusCode.Created);
        MiPosApiFactory.SetScopeHeader(client, "X-Branch-Id", registration.BranchId);
        var request = NewProduct(category.Id, "Café compartido", "00123");
        request.TracksInventory = true;
        request.InventoryQuantity = 10m;
        using var created = await client.PostAsJsonAsync(ProductsPath, request);
        var product = await ReadAsync<ProductResponse>(created, HttpStatusCode.Created);
        Assert.Equal(5000m, product.Price);
        Assert.Equal(10m, product.InventoryQuantity);

        using var branchCreated = await client.PostAsJsonAsync("/api/v1/branches", new { name = "Norte", usesTables = true, tableCount = 1 });
        var north = await ReadAsync<BranchResponse>(branchCreated, HttpStatusCode.Created);
        MiPosApiFactory.SetScopeHeader(client, "X-Branch-Id", north.Id);
        var productPath = $"{ProductsPath}/{product.Id}";
        using var pending = await client.GetAsync(productPath);
        var northProduct = await ReadAsync<ProductResponse>(pending, HttpStatusCode.OK);
        Assert.Null(northProduct.Price);
        Assert.Equal(10m, northProduct.InventoryQuantity);
        using var pendingCatalog = await client.GetAsync($"{ProductsPath}/sellable");
        Assert.Empty(await ReadAsync<List<SellableCategoryResponse>>(pendingCatalog, HttpStatusCode.OK));

        using var priced = await client.PutAsJsonAsync(productPath, new UpdateProductRequest
        {
            Name = product.Name,
            CategoryId = category.Id,
            UnitOfMeasureId = product.UnitOfMeasureId,
            Barcode = product.Barcode,
            Price = 6000m,
            IsSellable = true,
            IsActive = true
        });
        Assert.Equal(6000m, (await ReadAsync<ProductResponse>(priced, HttpStatusCode.OK)).Price);
        await AssertTableOrderAsync(client, dbContext, product, category.Id);

        var movementsPath = $"/api/v1/inventory/{product.Id}/movements";
        using var outbound = await client.PostAsJsonAsync(movementsPath,
            new { movementTypeId = (int)InventoryMovementType.Outbound, quantity = 2 });
        var movement = await ReadAsync<InventoryMovementResponse>(outbound, HttpStatusCode.Created);
        Assert.Equal(north.Id, movement.BranchId);
        Assert.Equal(8m, movement.ResultingQuantity);

        MiPosApiFactory.SetScopeHeader(client, "X-Branch-Id", registration.BranchId);
        using var center = await client.GetAsync(productPath);
        var centerProduct = await ReadAsync<ProductResponse>(center, HttpStatusCode.OK);
        Assert.Equal(5000m, centerProduct.Price);
        Assert.Equal(8m, centerProduct.InventoryQuantity);
        Assert.Null((await dbContext.ProductInventories.SingleAsync(item => item.ProductId == product.Id)).BranchId);

        using var history = await client.GetAsync(movementsPath);
        var movements = (await ReadAsync<PagedResponse<InventoryMovementResponse>>(history, HttpStatusCode.OK)).Items;
        Assert.Contains(movements, item => item.Id == movement.Id && item.BranchId == north.Id);
    }

    private static async Task AssertTableOrderAsync(HttpClient client, MiPosDbContext database, ProductResponse product, Guid categoryId)
    {
        const string tablesPath = "/api/v1/tables/operation";
        const string ordersPath = "/api/v1/orders";
        using var supplyCreated = await client.PostAsJsonAsync(ProductsPath, new CreateProductRequest
        {
            Name = "Insumo",
            CategoryId = categoryId,
            UnitOfMeasureId = (int)UnitOfMeasure.Unit,
            IsSellable = false,
            Price = 4000m
        });
        await ReadAsync<ProductResponse>(supplyCreated, HttpStatusCode.Created);
        using var inactiveCreated = await client.PostAsJsonAsync(ProductsPath, NewProduct(categoryId, "Producto inactivo"));
        var inactive = await ReadAsync<ProductResponse>(inactiveCreated, HttpStatusCode.Created);
        await database.Products.Where(item => item.Id == inactive.Id)
            .ExecuteUpdateAsync(items => items.SetProperty(item => item.IsActive, false));

        using var comboCreated = await client.PostAsJsonAsync("/api/v1/combos", new CreateComboRequest
        {
            Name = "Combo café",
            Price = 8000m,
            Components = [new() { ProductId = product.Id, Quantity = 1 }]
        });
        var combo = (await ReadAsync<ComboResponse>(comboCreated, HttpStatusCode.Created)).Product;

        using var catalog = await client.GetAsync($"{ProductsPath}/sellable");
        var categories = await ReadAsync<List<SellableCategoryResponse>>(catalog, HttpStatusCode.OK);
        Assert.Equal(2, categories.Count);
        Assert.Equal(6000m, Assert.Single(Assert.Single(categories, category => category.Id == categoryId).Products).Price);
        Assert.Equal(combo.Id, Assert.Single(Assert.Single(categories, category => category.Id == combo.CategoryId).Products).Id);
        using var byBarcode = await client.GetAsync($"{ProductsPath}/sellable?search=00123&categoryId={categoryId}");
        Assert.Equal(product.Id, Assert.Single(Assert.Single(
            await ReadAsync<List<SellableCategoryResponse>>(byBarcode, HttpStatusCode.OK)).Products).Id);

        using var available = await client.GetAsync(tablesPath);
        var table = Assert.Single(await ReadAsync<List<OperationTableResponse>>(available, HttpStatusCode.OK));
        Assert.True(table.IsAvailable);
        Assert.Null(table.CurrentOrder);

        var invalidNotesRequest = new
        {
            tableId = table.Id,
            items = new[] { new { productId = product.Id, quantity = 1m, notes = new string('a', 501) } }
        };
        using var missingDeviceTime = await client.PostAsJsonAsync(ordersPath, invalidNotesRequest);
        await ErrorHandlingTests.AssertApiError(missingDeviceTime, 400);
        client.DefaultRequestHeaders.Add("X-Device-DateTime", "2026-12-22T14:35:00-05:00");
        using var invalidNotes = await client.PostAsJsonAsync(ordersPath, invalidNotesRequest);
        await ErrorHandlingTests.AssertApiError(invalidNotes, 422);

        var orderRequest = new
        {
            tableId = table.Id,
            items = new[]
            {
                new { productId = product.Id, quantity = 2m, notes = "  Sin cebolla, por favor.  " },
                new { productId = combo.Id, quantity = 1m, notes = "   " }
            }
        };
        var attempts = await Task.WhenAll(client.PostAsJsonAsync(ordersPath, orderRequest),
            client.PostAsJsonAsync(ordersPath, orderRequest));
        using var first = attempts[0];
        using var second = attempts[1];
        var created = Assert.Single(attempts, response => response.StatusCode == HttpStatusCode.Created);
        Assert.Single(attempts, response => response.StatusCode == HttpStatusCode.Conflict);
        var order = await ReadAsync<OrderResponse>(created, HttpStatusCode.Created);
        Assert.Equal(20000m, order.Total);
        Assert.True(order.Number > 0);
        Assert.Equal("00123", order.Items[0].Barcode);
        Assert.Equal("Sin cebolla, por favor.", order.Items[0].Notes);
        Assert.Null(order.Items[1].Barcode);
        Assert.Null(order.Items[1].Notes);
        Assert.NotNull(await database.Orders.Where(item => item.Id == order.Id).SelectMany(item => item.Items)
            .Where(item => item.ProductId == combo.Id).Select(item => item.ComboComponentsSnapshot).SingleAsync());
        Assert.Equal("Sin cebolla, por favor.", await database.Orders.Where(item => item.Id == order.Id)
            .SelectMany(item => item.Items).Where(item => item.ProductId == product.Id).Select(item => item.Notes).SingleAsync());

        using var occupied = await client.GetAsync(tablesPath);
        var occupiedTable = Assert.Single(await ReadAsync<List<OperationTableResponse>>(occupied, HttpStatusCode.OK));
        Assert.False(occupiedTable.IsAvailable);
        Assert.Equal(order.Id, occupiedTable.CurrentOrder!.Id);
        Assert.Equal(2, occupiedTable.CurrentOrder.Items.Count);
        Assert.Equal("Sin cebolla, por favor.", occupiedTable.CurrentOrder.Items[0].Notes);
        Assert.Null(occupiedTable.CurrentOrder.Items[1].Notes);

        var addedAt = new DateTime(2026, 12, 22, 19, 35, 0, DateTimeKind.Utc);
        Assert.All(order.Items, item =>
        {
            Assert.NotEqual(Guid.Empty, item.AddedBy.UserId);
            Assert.Equal("Ana Ruiz", item.AddedBy.Name);
            Assert.Equal("Superadministrador", item.AddedBy.RoleName);
            Assert.Equal(addedAt, item.AddedAt);
        });

        var itemsPath = $"{ordersPath}/{order.Id}/items";
        client.DefaultRequestHeaders.Remove("X-Device-DateTime");
        client.DefaultRequestHeaders.Add("X-Device-DateTime", "2026-12-22T14:42:00-05:00");
        using var added = await client.PostAsJsonAsync(itemsPath,
            new { productId = product.Id, quantity = 1m, notes = "Extra" });
        var updated = await ReadAsync<OrderResponse>(added, HttpStatusCode.OK);
        Assert.Equal(26000m, updated.Total);
        Assert.Equal(3, updated.Items.Count);
        Assert.Equal(order.Version + 1, updated.Version);
        Assert.Equal(new DateTime(2026, 12, 22, 19, 42, 0, DateTimeKind.Utc), updated.Items[2].AddedAt);
        Assert.Equal(updated.Items[0].AddedBy.UserId, updated.Items[2].AddedBy.UserId);

        var removePath = $"{itemsPath}/{order.Items[1].Id}";
        using var removed = await client.DeleteAsync(removePath);
        var remaining = await ReadAsync<OrderResponse>(removed, HttpStatusCode.OK);
        Assert.Equal(18000m, remaining.Total);
        Assert.Equal(updated.Version + 1, remaining.Version);
        Assert.Equal("CANCELED", await database.Orders.Where(item => item.Id == order.Id).SelectMany(item => item.Items)
            .Where(item => item.Id == order.Items[1].Id).Select(item => item.Status).SingleAsync());

        using var refreshed = await client.GetAsync(tablesPath);
        var refreshedTable = Assert.Single(await ReadAsync<List<OperationTableResponse>>(refreshed, HttpStatusCode.OK));
        Assert.Equal(remaining.Version, refreshedTable.CurrentOrder!.Version);
        Assert.Equal(remaining.Total, refreshedTable.CurrentOrder.Total);
        Assert.Equal(updated.Items[2].AddedAt, refreshedTable.CurrentOrder.Items[1].AddedAt);
        Assert.Equal("Superadministrador", refreshedTable.CurrentOrder.Items[1].AddedBy.RoleName);
        await AssertCashCheckoutAsync(client, database, remaining, table.Id);
        await AssertTakeawayAndPackagingAsync(client, database, table.Id, product.Id, combo.Id);
    }

    private static async Task AssertCashCheckoutAsync(HttpClient client, MiPosDbContext database,
        OrderResponse order, Guid tableId)
    {
        var paymentPath = $"/api/v1/orders/{order.Id}/payments";
        using var closedRegister = await client.PostAsJsonAsync(paymentPath, new { amountReceived = 20000m });
        await ErrorHandlingTests.AssertApiError(closedRegister, 409);
        Assert.False(await database.Sales.AnyAsync(sale => sale.OrderId == order.Id));

        using var opened = await client.PostAsJsonAsync("/api/v1/cash-register-sessions", new { openingAmount = 0m });
        var session = await ReadAsync<CashRegisterSessionResponse>(opened, HttpStatusCode.Created);
        using var insufficient = await client.PostAsJsonAsync(paymentPath, new { amountReceived = 17999m });
        await ErrorHandlingTests.AssertApiError(insufficient, 422);
        Assert.False(await database.Sales.AnyAsync(sale => sale.OrderId == order.Id));
        Assert.Equal("OPEN", await database.Orders.Where(item => item.Id == order.Id)
            .Select(item => item.Status).SingleAsync());

        var attempts = await Task.WhenAll(client.PostAsJsonAsync(paymentPath, new { amountReceived = 20000m }),
            client.PostAsJsonAsync(paymentPath, new { amountReceived = 20000m }));
        using var first = attempts[0];
        using var second = attempts[1];
        var created = Assert.Single(attempts, response => response.StatusCode == HttpStatusCode.Created);
        Assert.Single(attempts, response => response.StatusCode == HttpStatusCode.Conflict);
        var result = await ReadAsync<PayOrderResponse>(created, HttpStatusCode.Created);
        Assert.Equal((order.Id, session.Id, 18000m, (decimal?)20000m, (decimal?)2000m),
            (result.OrderId, result.CashRegisterSessionId, result.AmountPaid, result.AmountReceived, result.ChangeGiven));

        var sale = await database.Sales.AsNoTracking().Include(item => item.Items).SingleAsync(item => item.OrderId == order.Id);
        Assert.Equal((result.SaleId, session.Id, session.BranchId, 18000m, "CONFIRMED"),
            (sale.Id, sale.CashRegisterSessionId, sale.BranchId, sale.Total, sale.Status));
        Assert.Equal(order.Items.Select(item => (item.Id, item.UnitPrice, item.LineTotal)),
            sale.Items.OrderBy(item => item.LineNumber).Select(item => (item.OrderItemId!.Value, item.UnitPrice, item.LineTotal)));
        var payment = await database.Payments.AsNoTracking().SingleAsync(item => item.SaleId == sale.Id);
        Assert.Equal((result.PaymentId, session.Id, 18000m, "CASH", "APPROVED"),
            (payment.Id, payment.CashRegisterSessionId, payment.Amount, payment.PaymentMethodCodeSnapshot, payment.Status));
        Assert.Equal(20000m, payment.AmountTendered);
        Assert.Equal(2000m, payment.ChangeGiven);
        Assert.False(await database.CashRegisterMovements.AnyAsync(item => item.CashRegisterSessionId == session.Id));

        using var current = await client.GetAsync("/api/v1/cash-register-sessions/current");
        var summary = (await ReadAsync<CashRegisterSessionResponse>(current, HttpStatusCode.OK)).Summary;
        Assert.Equal((18000m, 18000m, 0m, 0m, 0m, 18000m), (summary.TotalSold, summary.CashSales,
            summary.TransferSales, summary.ManualIncome, summary.ManualWithdrawals, summary.ExpectedCash));

        var closed = await database.Orders.AsNoTracking().SingleAsync(item => item.Id == order.Id);
        Assert.Equal("CLOSED", closed.Status);
        Assert.Equal(session.OpenedByUserId, closed.ClosedByUserId);
        Assert.NotNull(closed.ClosedAt);
        using var tables = await client.GetAsync("/api/v1/tables/operation");
        var table = Assert.Single(await ReadAsync<List<OperationTableResponse>>(tables, HttpStatusCode.OK),
            item => item.Id == tableId);
        Assert.True(table.IsAvailable);
        Assert.Null(table.CurrentOrder);

        using var openedTransferOrder = await client.PostAsJsonAsync("/api/v1/orders", new
        {
            tableId,
            items = new[] { new { productId = order.Items[0].ProductId, quantity = 1 } }
        });
        var transferOrder = await ReadAsync<OrderResponse>(openedTransferOrder, HttpStatusCode.Created);
        using var transferred = await client.PostAsJsonAsync($"/api/v1/orders/{transferOrder.Id}/payments",
            new { paymentMethodCode = "BANK_TRANSFER" });
        var transfer = await ReadAsync<PayOrderResponse>(transferred, HttpStatusCode.Created);
        Assert.Equal((session.Id, transferOrder.Total, "BANK_TRANSFER"),
            (transfer.CashRegisterSessionId, transfer.AmountPaid, transfer.PaymentMethodCode));
        Assert.Null(transfer.AmountReceived);
        Assert.Null(transfer.ChangeGiven);

        var transferredPayment = await database.Payments.AsNoTracking().SingleAsync(item => item.Id == transfer.PaymentId);
        Assert.Equal((session.Id, transfer.AmountPaid, "BANK_TRANSFER"),
            (transferredPayment.CashRegisterSessionId, transferredPayment.Amount, transferredPayment.PaymentMethodCodeSnapshot));
        Assert.False(transferredPayment.AffectsCashRegisterSnapshot);
        Assert.Null(transferredPayment.AmountTendered);
        Assert.Null(transferredPayment.ChangeGiven);
        Assert.Equal("CLOSED", await database.Orders.Where(item => item.Id == transferOrder.Id)
            .Select(item => item.Status).SingleAsync());

        using var updatedSession = await client.GetAsync("/api/v1/cash-register-sessions/current");
        var updatedSummary = (await ReadAsync<CashRegisterSessionResponse>(updatedSession, HttpStatusCode.OK)).Summary;
        Assert.Equal((18000m + transfer.AmountPaid, 18000m, transfer.AmountPaid, 18000m),
            (updatedSummary.TotalSold, updatedSummary.CashSales, updatedSummary.TransferSales, updatedSummary.ExpectedCash));
    }

    private static async Task AssertTakeawayAndPackagingAsync(HttpClient client, MiPosDbContext database,
        Guid tableId, Guid productId, Guid comboId)
    {
        const string ordersPath = "/api/v1/orders";
        const string tablesPath = "/api/v1/tables/operation";
        var branchId = await database.RestaurantTables.Where(table => table.Id == tableId)
            .Select(table => table.BranchId).SingleAsync();
        await database.Branches.Where(branch => branch.Id == branchId).ExecuteUpdateAsync(setters => setters
            .SetProperty(branch => branch.PackagingChargeEnabled, true)
            .SetProperty(branch => branch.PackagingChargeAmount, 2000m)
            .SetProperty(branch => branch.PackagingChargeMode, "PER_TAKEAWAY_UNIT"));

        using var created = await client.PostAsJsonAsync(ordersPath, new
        {
            tableId,
            items = new[]
            {
                new { productId, quantity = 2m, isTakeaway = true },
                new { productId = comboId, quantity = 1m, isTakeaway = false }
            }
        });
        var order = await ReadAsync<OrderResponse>(created, HttpStatusCode.Created);
        Assert.Equal((21, 20000m, 4000m, 24000m), (order.OrderTypeId, order.ProductsSubtotal, order.PackagingCharge, order.Total));
        Assert.Equal(2m, Assert.Single(order.CategorySummary, item => item.Name == "Cafés").Quantity);
        Assert.Equal(1m, Assert.Single(order.CategorySummary, item => item.Name == "Combos").Quantity);

        var item = order.Items[0];
        var orderPath = $"{ordersPath}/{order.Id}";
        using var edited = await client.PatchAsJsonAsync($"{orderPath}/items/{item.Id}",
            new { quantity = 3m, isTakeaway = false });
        var updated = await ReadAsync<OrderResponse>(edited, HttpStatusCode.OK);
        Assert.Equal((26000m, 0m, 26000m), (updated.ProductsSubtotal, updated.PackagingCharge, updated.Total));
        Assert.Equal((item.UnitPrice, item.AddedAt, item.AddedBy.UserId),
            (updated.Items[0].UnitPrice, updated.Items[0].AddedAt, updated.Items[0].AddedBy.UserId));
        Assert.Equal(3m, Assert.Single(updated.CategorySummary, category => category.Name == "Cafés").Quantity);

        using var all = await client.PatchAsJsonAsync($"{orderPath}/takeaway", new { isTakeaway = true });
        var allTakeaway = await ReadAsync<OrderResponse>(all, HttpStatusCode.OK);
        Assert.All(allTakeaway.Items, row => Assert.True(row.IsTakeaway));
        Assert.Equal(8000m, allTakeaway.PackagingCharge);
        Assert.Equal(21, allTakeaway.OrderTypeId);

        await database.Branches.Where(branch => branch.Id == branchId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(branch => branch.PackagingChargeMode, "PER_ORDER"));
        using var listed = await client.GetAsync(tablesPath);
        var table = Assert.Single(await ReadAsync<List<OperationTableResponse>>(listed, HttpStatusCode.OK));
        Assert.NotNull(table.CurrentOrder);
        Assert.Equal((26000m, 2000m, 28000m),
            (table.CurrentOrder.ProductsSubtotal, table.CurrentOrder.PackagingCharge, table.CurrentOrder.Total));

        using var paid = await client.PostAsJsonAsync($"{orderPath}/payments", new { amountReceived = 30000m });
        var payment = await ReadAsync<PayOrderResponse>(paid, HttpStatusCode.Created);
        Assert.Equal(28000m, payment.AmountPaid);
        var sale = await database.Sales.AsNoTracking().Include(sale => sale.Items).SingleAsync(sale => sale.Id == payment.SaleId);
        Assert.Equal((26000m, 2000m, 28000m), (sale.Subtotal, sale.TotalCharges, sale.Total));
        Assert.Contains("PER_ORDER", sale.ChargesSnapshot);
        Assert.All(sale.Items, row => Assert.True(row.IsTakeaway));

        using var takeaway = await client.PostAsJsonAsync(ordersPath, new
        {
            orderTypeId = 22,
            items = new[] { new { productId, quantity = 1m } }
        });
        var standalone = await ReadAsync<OrderResponse>(takeaway, HttpStatusCode.Created);
        Assert.Equal(22, standalone.OrderTypeId);
        Assert.Null(standalone.TableId);
        Assert.True(Assert.Single(standalone.Items).IsTakeaway);

        using var another = await client.PostAsJsonAsync(ordersPath, new
        {
            tableId,
            items = new[] { new { productId, quantity = 1m } }
        });
        var orderToCancel = await ReadAsync<OrderResponse>(another, HttpStatusCode.Created);
        using var canceled = await client.DeleteAsync($"{ordersPath}/{orderToCancel.Id}");
        Assert.Equal("CANCELED", (await ReadAsync<OrderResponse>(canceled, HttpStatusCode.OK)).Status);
        using var available = await client.GetAsync(tablesPath);
        Assert.True(Assert.Single(await ReadAsync<List<OperationTableResponse>>(available, HttpStatusCode.OK)).IsAvailable);
        Assert.False(await database.Sales.AnyAsync(sale => sale.OrderId == orderToCancel.Id));
    }

    private static CreateProductRequest NewProduct(Guid categoryId, string name, string? barcode = null) => new()
    {
        Name = name,
        CategoryId = categoryId,
        ProductTypeId = (int)ProductType.Product,
        UnitOfMeasureId = (int)UnitOfMeasure.Unit,
        Barcode = barcode,
        Price = 5000m
    };

    private static Business NewBusiness(string name) => new()
    {
        Id = Guid.NewGuid(),
        Name = name,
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
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(ConnectionVariable)))
            {
                Skip = $"Set {ConnectionVariable} to a disposable empty mipos_test_ database.";
            }
        }
    }
}
