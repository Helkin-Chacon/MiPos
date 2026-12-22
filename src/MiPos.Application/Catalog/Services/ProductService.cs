using Microsoft.EntityFrameworkCore;
using MiPos.Application.Catalog.Interfaces;
using MiPos.Application.Catalog.Requests;
using MiPos.Application.Catalog.Responses;
using MiPos.Application.Common.Exceptions;
using MiPos.Application.Common.Interfaces;
using MiPos.Application.Common.Responses;
using MiPos.Application.Identity.Interfaces;
using MiPos.Application.Inventory.Interfaces;
using MiPos.Application.Organization.Interfaces;
using MiPos.Domain.Constants.Catalog;
using MiPos.Domain.Entities.Catalog;
using MiPos.Domain.Enums.Organization;
using MiPos.Domain.Enums.Typologies;

namespace MiPos.Application.Catalog.Services;

public class ProductService(IMiPosDbContext dbContext, ICategoryService categoryService, IInventoryService inventoryService,
    IBranchService branchService, IProfileService profiles)
    : IProductService
{
    private const decimal MaximumDecimalValue = 99999999999999.9999m;

    #region Single Products

    public Task<PagedResponse<ProductResponse>> GetProductsAsync(Guid businessId, Guid? branchId, ProductListRequest request, CancellationToken cancellationToken) =>
        ListProductsAsync(BusinessProducts(businessId), request, cancellationToken, branchId);

    public async Task<List<SellableCategoryResponse>> GetSellableProductsAsync(Guid businessId, Guid branchId,
        string? search, Guid? categoryId, CancellationToken cancellationToken)
    {
        var profile = await profiles.GetCurrentUserAsync(cancellationToken);
        if (profile.BusinessId != businessId || !profile.Branches.Any(branch => branch.Id == branchId))
        {
            throw new NotFoundException("Sede no encontrada", "No existe una sede disponible con ese identificador.");
        }

        await branchService.FindBranchAsync(businessId, branchId, cancellationToken);
        var products = BusinessProducts(businessId);
        if (categoryId is Guid selectedCategory)
        {
            products = products.Where(product => product.CategoryId == selectedCategory);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            var name = term.ToUpperInvariant();
            products = products.Where(product => product.Name.ToUpper().Contains(name) || product.Barcode == term);
        }

        var rows = await (
            from product in SellableProducts(products, branchId)
            join category in dbContext.Categories.AsNoTracking().Where(category => category.BusinessId == businessId)
                on product.CategoryId equals (Guid?)category.Id
            orderby category.SortOrder, category.Name, category.Id, product.Name, product.Id
            select new
            {
                CategoryId = category.Id,
                CategoryName = category.Name,
                Product = new SellableProductResponse
                {
                    Id = product.Id,
                    Name = product.Name,
                    Barcode = product.Barcode,
                    Price = product.Price!.Value,
                    HasImage = product.HasImage,
                    UpdatedAt = product.UpdatedAt
                }
            }).ToListAsync(cancellationToken);

        return rows.GroupBy(row => new { row.CategoryId, row.CategoryName })
            .Select(category => new SellableCategoryResponse
            {
                Id = category.Key.CategoryId,
                Name = category.Key.CategoryName,
                Products = category.Select(row => row.Product).ToList()
            }).ToList();
    }

    public Task<List<ProductResponse>> GetSellableProductsByIdsAsync(Guid businessId, Guid branchId,
        IReadOnlyCollection<Guid> productIds, CancellationToken cancellationToken) =>
        SellableProducts(BusinessProducts(businessId).Where(product => productIds.Contains(product.Id)), branchId)
            .ToListAsync(cancellationToken);

    public Task<List<ProductImageResponse>> GetProductImagesAsync(Guid businessId, IReadOnlyCollection<Guid> productIds,
        CancellationToken cancellationToken)
    {
        var ids = productIds.Where(id => id != Guid.Empty).Distinct().ToArray();
        return dbContext.Products.AsNoTracking()
            .Where(product => product.BusinessId == businessId && product.DeletedAt == null && ids.Contains(product.Id) &&
                product.ImagePath != null && product.ImagePath != "")
            .Select(product => new ProductImageResponse { ProductId = product.Id, ImageBase64 = product.ImagePath! })
            .ToListAsync(cancellationToken);
    }

    private IQueryable<ProductResponse> SellableProducts(IQueryable<Product> products, Guid branchId) =>
        ProjectProducts(products.AsNoTracking().Where(product => product.IsActive && product.IsSellable), branchId)
            .Where(product => product.Price.HasValue);

    public async Task<ProductResponse> GetProductAsync(Guid businessId, Guid? branchId, Guid productId, CancellationToken cancellationToken)
    {
        var query = BusinessProducts(businessId).AsNoTracking().Where(product => product.Id == productId);
        return await ProjectProducts(query, branchId).SingleOrDefaultAsync(cancellationToken) ?? throw ProductNotFound();
    }

    public async Task<ProductResponse> GetProductByBarcodeAsync(Guid businessId, Guid? branchId, string barcode, CancellationToken cancellationToken)
    {
        var normalizedBarcode = barcode.Trim();
        var query = BusinessProducts(businessId).AsNoTracking().Where(product => product.Barcode == normalizedBarcode);
        return await ProjectProducts(query, branchId).SingleOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Producto no encontrado", "No existe un producto con ese código de barras.");
    }

    public async Task<ProductResponse> CreateProductAsync(Guid businessId, Guid? branchId, CreateProductRequest request, CancellationToken cancellationToken)
    {
        var productTypeId = request.ProductTypeId ?? (int)ProductType.Product;
        await ValidateProductAsync(businessId, request, productTypeId, null, cancellationToken);
        var imagePath = ProductImageNormalizer.Normalize(request.ImageBase64);
        var product = NewProduct(businessId, request, productTypeId);
        product.ImagePath = imagePath;

        dbContext.Products.Add(product);
        await SavePriceAsync(product, branchId, request.Price, cancellationToken);
        if (request.TracksInventory == true || request.InventoryQuantity.HasValue)
        {
            await inventoryService.UpdateProductInventoryAsync(product, branchId, request.TracksInventory,
                request.InventoryQuantity, cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return await GetProductAsync(businessId, branchId, product.Id, cancellationToken);
    }

    public async Task<ProductResponse> UpdateProductAsync(
        Guid businessId, Guid? branchId, Guid productId, UpdateProductRequest request, CancellationToken cancellationToken)
    {
        var product = await BusinessProducts(businessId).SingleOrDefaultAsync(item => item.Id == productId, cancellationToken)
            ?? throw ProductNotFound();
        if (await ComboCategories(businessId).AnyAsync(category => category.Id == product.CategoryId, cancellationToken))
        {
            throw new BusinessValidationException("Edición no disponible", "Este endpoint solo edita productos y servicios.");
        }

        var productTypeId = request.ProductTypeId ?? product.ProductTypeId;
        await ValidateProductAsync(businessId, request, productTypeId, product.CategoryId, cancellationToken);
        var imagePath = ProductImageNormalizer.NormalizeForUpdate(request.ImageBase64, product.ImagePath);

        product.Name = request.Name.Trim();
        product.Description = NormalizeOptional(request.Description);
        product.ImagePath = imagePath;
        product.CategoryId = request.CategoryId;
        product.ProductTypeId = productTypeId;
        product.UnitOfMeasureId = request.UnitOfMeasureId;
        product.Barcode = NormalizeOptional(request.Barcode);
        product.IsSellable = request.IsSellable;
        await SavePriceAsync(product, branchId, request.Price, cancellationToken);
        product.IsActive = request.IsActive;
        product.UpdatedAt = DateTime.UtcNow;
        product.Version++;

        await inventoryService.UpdateProductInventoryAsync(product, branchId, request.TracksInventory,
            request.InventoryQuantity, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return await GetProductAsync(businessId, branchId, product.Id, cancellationToken);
    }

    private async Task ValidateProductAsync(
        Guid businessId, CreateProductRequest request, int productTypeId, Guid? previousCategoryId,
        CancellationToken cancellationToken)
    {
        if (productTypeId is not ((int)ProductType.Product or (int)ProductType.Service)
            || !await IsActiveTypologyAsync(productTypeId, TypologyGroup.ProductType, cancellationToken))
        {
            throw new BusinessValidationException("Tipo de producto inválido", "Selecciona Producto o Servicio.");
        }

        await ValidateCatalogFieldsAsync(businessId, request, previousCategoryId, cancellationToken);
    }

    private static NotFoundException ProductNotFound() =>
        new("Producto no encontrado", "No existe un producto con ese identificador.");

    #endregion

    #region Combos

    public Task<PagedResponse<ProductResponse>> GetCombosAsync(Guid businessId, Guid? branchId, ProductListRequest request, CancellationToken cancellationToken) =>
        ListProductsAsync(BusinessCombos(businessId), request, cancellationToken, branchId);

    public async Task<ComboResponse> GetComboAsync(Guid businessId, Guid? branchId, Guid comboId, CancellationToken cancellationToken)
    {
        var query = BusinessCombos(businessId).AsNoTracking().Where(product => product.Id == comboId);
        var product = await ProjectProducts(query, branchId).SingleOrDefaultAsync(cancellationToken)
            ?? throw ComboNotFound();

        var components = await (
            from component in dbContext.ComboComponents.AsNoTracking()
            join item in dbContext.Products.AsNoTracking()
                on new { Id = component.ProductId, component.BusinessId } equals new { item.Id, item.BusinessId }
            where component.BusinessId == businessId && component.ComboId == comboId
            orderby component.SortOrder
            select new ComboComponentResponse
            {
                ProductId = item.Id,
                Name = item.Name,
                Quantity = component.Quantity
            }).ToListAsync(cancellationToken);

        return new ComboResponse { Product = product, Components = components };
    }

    public async Task<ComboResponse> CreateComboAsync(Guid businessId, Guid? branchId, CreateComboRequest request, CancellationToken cancellationToken)
    {
        var productRequest = await ValidateComboAsync(businessId, request, cancellationToken);
        var combo = NewProduct(businessId, productRequest, (int)ProductType.Product);
        var components = await BuildComboComponentsAsync(combo, request, combo.CreatedAt, cancellationToken);
        dbContext.Products.Add(combo);
        await SavePriceAsync(combo, branchId, productRequest.Price, cancellationToken);
        dbContext.ComboComponents.AddRange(components);
        await dbContext.SaveChangesAsync(cancellationToken);
        return await GetComboAsync(businessId, branchId, combo.Id, cancellationToken);
    }

    public async Task<ComboResponse> UpdateComboAsync(Guid businessId, Guid? branchId, Guid comboId, UpdateComboRequest request, CancellationToken cancellationToken)
    {
        var combo = await BusinessCombos(businessId).SingleOrDefaultAsync(
            product => product.Id == comboId, cancellationToken)
            ?? throw ComboNotFound();
        var productRequest = await ValidateComboAsync(businessId, request, cancellationToken);
        var now = DateTime.UtcNow;
        var components = await BuildComboComponentsAsync(combo, request, now, cancellationToken);
        var existing = await dbContext.ComboComponents
            .Where(component => component.BusinessId == businessId && component.ComboId == comboId)
            .ToDictionaryAsync(component => component.ProductId, cancellationToken);

        foreach (var component in components)
        {
            if (existing.Remove(component.ProductId, out var current))
            {
                current.Quantity = component.Quantity;
                current.SortOrder = component.SortOrder;
                current.UpdatedAt = now;
                current.Version++;
            }
            else
            {
                dbContext.ComboComponents.Add(component);
            }
        }

        dbContext.ComboComponents.RemoveRange(existing.Values);
        combo.Name = productRequest.Name.Trim();
        combo.Description = NormalizeOptional(productRequest.Description);
        await SavePriceAsync(combo, branchId, productRequest.Price, cancellationToken);
        combo.IsActive = request.IsActive;
        combo.UpdatedAt = now;
        combo.Version++;

        await dbContext.SaveChangesAsync(cancellationToken);
        return await GetComboAsync(businessId, branchId, comboId, cancellationToken);
    }

    private async Task<CreateProductRequest> ValidateComboAsync(
        Guid businessId, CreateComboRequest request, CancellationToken cancellationToken)
    {
        var categoryId = await ComboCategories(businessId).Select(category => (Guid?)category.Id)
            .SingleOrDefaultAsync(cancellationToken);
        if (categoryId is null)
        {
            var category = await categoryService.CreateCategoryAsync(businessId, new CreateCategoryRequest
            {
                Code = CategoryCodes.Combos,
                Name = "Combos"
            }, cancellationToken);
            categoryId = category.Id;
        }

        var productRequest = new CreateProductRequest
        {
            Name = request.Name,
            Description = request.Description,
            CategoryId = categoryId,
            Price = request.Price,
            UnitOfMeasureId = (int)UnitOfMeasure.Unit
        };
        await ValidateCatalogFieldsAsync(businessId, productRequest, previousCategoryId: null, cancellationToken,
            allowComboCategory: true);
        return productRequest;
    }

    private async Task<List<ComboComponent>> BuildComboComponentsAsync(Product combo, CreateComboRequest request, DateTime now, CancellationToken cancellationToken)
    {
        var components = new List<ComboComponent>();
        var productIds = new HashSet<Guid>();
        foreach (var component in request.Components)
        {
            if (component is null || !IsPositiveCatalogDecimal(component.Quantity) || !productIds.Add(component.ProductId))
            {
                throw new BusinessValidationException("Composición inválida",
                    "Incluye productos distintos y cantidades positivas con hasta cuatro decimales.");
            }

            components.Add(new ComboComponent
            {
                Id = Guid.NewGuid(),
                BusinessId = combo.BusinessId,
                ComboId = combo.Id,
                ProductId = component.ProductId,
                Quantity = component.Quantity,
                SortOrder = components.Count,
                CreatedAt = now,
                UpdatedAt = now
            });
        }

        var validCount = await BusinessProducts(combo.BusinessId).CountAsync(
            product => productIds.Contains(product.Id) && product.CategoryId != combo.CategoryId, cancellationToken);
        if (validCount != components.Count)
        {
            throw new BusinessValidationException("Composición inválida",
                "Los componentes deben pertenecer al negocio y no pueden ser combos.");
        }

        return components;
    }

    private static NotFoundException ComboNotFound() =>
        new("Combo no encontrado", "No existe un combo con ese identificador.");

    #endregion

    private static Product NewProduct(Guid businessId, CreateProductRequest request, int productTypeId)
    {
        var now = DateTime.UtcNow;
        return new Product
        {
            Id = Guid.NewGuid(),
            BusinessId = businessId,
            Name = request.Name.Trim(),
            Description = NormalizeOptional(request.Description),
            CategoryId = request.CategoryId,
            ProductTypeId = productTypeId,
            UnitOfMeasureId = request.UnitOfMeasureId,
            Barcode = NormalizeOptional(request.Barcode),
            IsSellable = request.IsSellable,
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    private async Task<PagedResponse<ProductResponse>> ListProductsAsync(IQueryable<Product> query,
        ProductListRequest request, CancellationToken cancellationToken, Guid? branchId = null)
    {
        query = query.AsNoTracking();
        if (request.CategoryId is Guid categoryId)
        {
            query = query.Where(product => product.CategoryId == categoryId);
        }

        if (request.IsActive is bool isActive)
        {
            query = query.Where(product => product.IsActive == isActive);
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim().ToUpperInvariant();
            query = query.Where(product => product.Name.ToUpper().Contains(search));
        }

        var count = await query.CountAsync(cancellationToken);
        var offset = (long)(request.Page - 1) * request.PageSize;
        var products = query.OrderBy(product => product.Name).ThenBy(product => product.Id);
        return new PagedResponse<ProductResponse>
        {
            Items = offset < count
                ? await ProjectProducts(products.Skip((int)offset).Take(request.PageSize), branchId).ToListAsync(cancellationToken)
                : [],
            Page = request.Page,
            PageSize = request.PageSize,
            TotalCount = count,
            TotalPages = (int)Math.Ceiling((decimal)count / request.PageSize)
        };
    }

    private IQueryable<Category> ComboCategories(Guid businessId) =>
        dbContext.Categories.Where(category => category.BusinessId == businessId && category.Code == CategoryCodes.Combos);

    private IQueryable<Product> BusinessCombos(Guid businessId)
    {
        var categories = ComboCategories(businessId);
        return BusinessProducts(businessId).Where(product => categories.Any(category => category.Id == product.CategoryId));
    }

    private IQueryable<Product> BusinessProducts(Guid businessId) =>
        dbContext.Products.Where(product => product.BusinessId == businessId && product.DeletedAt == null);

    private IQueryable<ProductResponse> ProjectProducts(IQueryable<Product> products, Guid? branchId = null) =>
        from product in products
        join business in dbContext.Businesses.AsNoTracking() on product.BusinessId equals business.Id
        from balance in dbContext.ProductInventories.AsNoTracking()
            .Where(item => item.ProductId == product.Id && item.BusinessId == product.BusinessId &&
                (business.InventoryMode == InventoryMode.Shared
                    ? item.BranchId == null
                    : branchId != null && item.BranchId == branchId))
            .DefaultIfEmpty()
        join price in dbContext.ProductBranchPrices.AsNoTracking().Where(item => item.BranchId == branchId)
            on new { ProductId = product.Id, product.BusinessId } equals new { price.ProductId, price.BusinessId } into prices
        from branchPrice in prices.DefaultIfEmpty()
        orderby product.Name, product.Id
        select new ProductResponse
        {
            Id = product.Id,
            BusinessId = product.BusinessId,
            Name = product.Name,
            Description = product.Description,
            CategoryId = product.CategoryId,
            ProductTypeId = product.ProductTypeId,
            UnitOfMeasureId = product.UnitOfMeasureId,
            Barcode = product.Barcode,
            HasImage = product.ImagePath != null && product.ImagePath != "",
            IsSellable = product.IsSellable,
            IsActive = product.IsActive,
            Price = business.PriceMode == PriceMode.Shared ? product.Price : branchPrice == null ? null : branchPrice.Price,
            TracksInventory = balance != null && balance.TracksInventory,
            InventoryQuantity = balance != null ? balance.CurrentQuantity : null,
            CurrencyCode = business.CurrencyCode,
            CreatedAt = product.CreatedAt,
            UpdatedAt = product.UpdatedAt
        };

    private async Task ValidateCatalogFieldsAsync(
        Guid businessId, CreateProductRequest request, Guid? previousCategoryId, CancellationToken cancellationToken,
        bool allowComboCategory = false)
    {
        if (!await IsActiveTypologyAsync(request.UnitOfMeasureId, TypologyGroup.UnitOfMeasure, cancellationToken))
        {
            throw new BusinessValidationException("Unidad de medida inválida", "Selecciona una unidad de medida activa.");
        }

        if (request.CategoryId is Guid categoryId)
        {
            var categoryCode = await dbContext.Categories.Where(category => category.Id == categoryId &&
                category.BusinessId == businessId && (category.IsActive || category.Id == previousCategoryId))
                .Select(category => category.Code).SingleOrDefaultAsync(cancellationToken);
            if (categoryCode is null)
            {
                throw new BusinessValidationException("Categoría inválida", "Selecciona una categoría activa del negocio.");
            }

            if (!allowComboCategory && categoryCode == CategoryCodes.Combos)
            {
                throw new BusinessValidationException("Categoría reservada", "Crea los combos desde el módulo de combos.");
            }
        }
        else if (request.IsSellable)
        {
            throw new BusinessValidationException("Categoría requerida", "Selecciona una categoría para el producto vendible.");
        }

        if (request.Price is decimal price)
        {
            if (!IsPositiveCatalogDecimal(price))
            {
                throw new BusinessValidationException("Precio inválido",
                    "Ingresa un precio positivo con hasta 14 dígitos enteros y hasta 4 decimales.");
            }
        }
    }

    private async Task SavePriceAsync(Product product, Guid? branchId, decimal? price, CancellationToken cancellationToken)
    {
        var mode = await dbContext.Businesses.Where(business => business.Id == product.BusinessId)
            .Select(business => business.PriceMode).SingleAsync(cancellationToken);
        if (mode == PriceMode.Shared)
        {
            if (product.IsSellable && price is null)
            {
                throw new BusinessValidationException("Precio requerido", "Ingresa un precio para el producto vendible.");
            }

            product.Price = price;
            return;
        }

        if (branchId is not Guid selectedBranch)
        {
            if (price is not null)
            {
                throw new BusinessValidationException("Sede requerida", "Selecciona una sede para guardar su precio.");
            }

            return;
        }

        await branchService.FindBranchAsync(product.BusinessId, selectedBranch, cancellationToken);
        var branchPrice = await dbContext.ProductBranchPrices.SingleOrDefaultAsync(item =>
            item.BusinessId == product.BusinessId && item.ProductId == product.Id && item.BranchId == selectedBranch,
            cancellationToken);

        if (price is decimal amount)
        {
            if (branchPrice is null)
            {
                dbContext.ProductBranchPrices.Add(new ProductBranchPrice
                {
                    BusinessId = product.BusinessId,
                    ProductId = product.Id,
                    BranchId = selectedBranch,
                    Price = amount
                });
            }
            else
            {
                branchPrice.Price = amount;
            }
        }
        else if (branchPrice is not null)
        {
            dbContext.ProductBranchPrices.Remove(branchPrice);
        }
    }

    private static bool IsPositiveCatalogDecimal(decimal value) =>
        value > 0 && value <= MaximumDecimalValue && decimal.Round(value, 4) == value;

    private Task<bool> IsActiveTypologyAsync(int id, TypologyGroup group, CancellationToken cancellationToken) =>
        dbContext.Typologies.AnyAsync(typology => typology.Id == id && typology.GroupId == (int)group && typology.IsActive,
            cancellationToken);

    private static string? NormalizeOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
