using MiPos.Application.Catalog.Requests;
using MiPos.Application.Catalog.Responses;
using MiPos.Application.Common.Responses;

namespace MiPos.Application.Catalog.Interfaces;

public interface IProductService
{
    Task<PagedResponse<ProductResponse>> GetProductsAsync(Guid businessId, ProductListRequest request, CancellationToken cancellationToken);
    Task<ProductResponse> GetProductAsync(Guid businessId, Guid productId, CancellationToken cancellationToken);
    Task<ProductResponse> GetProductByBarcodeAsync(Guid businessId, string barcode, CancellationToken cancellationToken);
    Task<ProductResponse> CreateProductAsync(Guid businessId, CreateProductRequest request, CancellationToken cancellationToken);
    Task<ProductResponse> UpdateProductAsync(Guid businessId, Guid productId, UpdateProductRequest request, CancellationToken cancellationToken);
    Task<PagedResponse<ProductResponse>> GetCombosAsync(Guid businessId, ProductListRequest request, CancellationToken cancellationToken);
    Task<ComboResponse> GetComboAsync(Guid businessId, Guid comboId, CancellationToken cancellationToken);
    Task<ComboResponse> CreateComboAsync(Guid businessId, CreateComboRequest request, CancellationToken cancellationToken);
    Task<ComboResponse> UpdateComboAsync(Guid businessId, Guid comboId, UpdateComboRequest request, CancellationToken cancellationToken);
}
