using MiPos.Application.Catalog.Requests;
using MiPos.Application.Catalog.Responses;
using MiPos.Application.Common.Responses;

namespace MiPos.Application.Catalog.Interfaces;

public interface IProductService
{
    Task<PagedResponse<ProductResponse>> GetProductsAsync(Guid businessId, Guid? branchId, ProductListRequest request, CancellationToken cancellationToken);
    Task<List<SellableCategoryResponse>> GetSellableProductsAsync(Guid businessId, Guid branchId,
        string? search, Guid? categoryId, CancellationToken cancellationToken);
    Task<List<ProductResponse>> GetSellableProductsByIdsAsync(Guid businessId, Guid branchId, IReadOnlyCollection<Guid> productIds,
        CancellationToken cancellationToken);
    Task<List<ProductImageResponse>> GetProductImagesAsync(Guid businessId, IReadOnlyCollection<Guid> productIds,
        CancellationToken cancellationToken);
    Task<ProductResponse> GetProductAsync(Guid businessId, Guid? branchId, Guid productId, CancellationToken cancellationToken);
    Task<ProductResponse> GetProductByBarcodeAsync(Guid businessId, Guid? branchId, string barcode, CancellationToken cancellationToken);
    Task<ProductResponse> CreateProductAsync(Guid businessId, Guid? branchId, CreateProductRequest request, CancellationToken cancellationToken);
    Task<ProductResponse> UpdateProductAsync(Guid businessId, Guid? branchId, Guid productId, UpdateProductRequest request, CancellationToken cancellationToken);
    Task<PagedResponse<ProductResponse>> GetCombosAsync(Guid businessId, Guid? branchId, ProductListRequest request, CancellationToken cancellationToken);
    Task<ComboResponse> GetComboAsync(Guid businessId, Guid? branchId, Guid comboId, CancellationToken cancellationToken);
    Task<ComboResponse> CreateComboAsync(Guid businessId, Guid? branchId, CreateComboRequest request, CancellationToken cancellationToken);
    Task<ComboResponse> UpdateComboAsync(Guid businessId, Guid? branchId, Guid comboId, UpdateComboRequest request, CancellationToken cancellationToken);
}
