using Microsoft.EntityFrameworkCore;
using MiPos.Application.Catalog.Interfaces;
using MiPos.Application.Catalog.Requests;
using MiPos.Application.Catalog.Responses;
using MiPos.Application.Common.Exceptions;
using MiPos.Application.Common.Interfaces;
using MiPos.Application.Common.Responses;
using MiPos.Application.Inventory.Interfaces;
using MiPos.Domain.Constants.Catalog;
using MiPos.Domain.Entities.Catalog;
using MiPos.Domain.Enums.Typologies;

namespace MiPos.Application.Catalog.Services;

public class ProductService(IMiPosDbContext dbContext, ICategoryService categoryService, IInventoryService inventoryService)
    : IProductService
{
    private const decimal MaximumDecimalValue = 99999999999999.9999m;

    #region Single Products

    public Task<PagedResponse<ProductResponse>> GetProductsAsync(Guid businessId, Guid? branchId, ProductListRequest request, CancellationToken cancellationToken) =>
        ListProductsAsync(BusinessProducts(businessId), request, cancellationToken, branchId);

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
        var product = NewProduct(businessId, request, productTypeId);

        dbContext.Products.Add(product);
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

        product.Name = request.Name.Trim();
        product.Description = NormalizeOptional(request.Description);
        product.CategoryId = request.CategoryId;
        product.ProductTypeId = productTypeId;
        product.UnitOfMeasureId = request.UnitOfMeasureId;
        product.Barcode = NormalizeOptional(request.Barcode);
        product.IsSellable = request.IsSellable;
        product.Price = request.Price;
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

    public Task<PagedResponse<ProductResponse>> GetCombosAsync(Guid businessId, ProductListRequest request, CancellationToken cancellationToken) =>
        ListProductsAsync(BusinessCombos(businessId), request, cancellationToken);

    public async Task<ComboResponse> GetComboAsync(Guid businessId, Guid comboId, CancellationToken cancellationToken)
    {
        var query = BusinessCombos(businessId).AsNoTracking().Where(product => product.Id == comboId);
        var product = await ProjectProducts(query).SingleOrDefaultAsync(cancellationToken)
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

    public async Task<ComboResponse> CreateComboAsync(Guid businessId, CreateComboRequest request, CancellationToken cancellationToken)
    {
        var productRequest = await ValidateComboAsync(businessId, request, cancellationToken);
        var combo = NewProduct(businessId, productRequest, (int)ProductType.Product);
        var components = await BuildComboComponentsAsync(combo, request, combo.CreatedAt, cancellationToken);
        dbContext.Products.Add(combo);
        dbContext.ComboComponents.AddRange(components);
        await dbContext.SaveChangesAsync(cancellationToken);
        return await GetComboAsync(businessId, combo.Id, cancellationToken);
    }

    public async Task<ComboResponse> UpdateComboAsync(Guid businessId, Guid comboId, UpdateComboRequest request, CancellationToken cancellationToken)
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
        combo.Price = productRequest.Price;
        combo.IsActive = request.IsActive;
        combo.UpdatedAt = now;
        combo.Version++;

        await dbContext.SaveChangesAsync(cancellationToken);
        return await GetComboAsync(businessId, comboId, cancellationToken);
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
            Price = request.Price,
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
        join inventory in dbContext.ProductInventories.AsNoTracking().Where(item => item.BranchId == branchId)
            on new { ProductId = product.Id, product.BusinessId } equals new { inventory.ProductId, inventory.BusinessId }
            into inventories
        from balance in inventories.DefaultIfEmpty()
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
            IsSellable = product.IsSellable,
            IsActive = product.IsActive,
            Price = product.Price,
            TracksInventory = balance != null && balance.TracksInventory,
            InventoryQuantity = balance == null ? null : balance.CurrentQuantity,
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
        else if (request.IsSellable)
        {
            throw new BusinessValidationException("Precio requerido", "Ingresa un precio para el producto vendible.");
        }
    }

    private static bool IsPositiveCatalogDecimal(decimal value) =>
        value > 0 && value <= MaximumDecimalValue && decimal.Round(value, 4) == value;

    private Task<bool> IsActiveTypologyAsync(int id, TypologyGroup group, CancellationToken cancellationToken) =>
        dbContext.Typologies.AnyAsync(typology => typology.Id == id && typology.GroupId == (int)group && typology.IsActive,
            cancellationToken);

    private static string? NormalizeOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
