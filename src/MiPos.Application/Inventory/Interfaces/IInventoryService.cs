using MiPos.Application.Common.Responses;
using MiPos.Application.Inventory.Requests;
using MiPos.Application.Inventory.Responses;
using MiPos.Domain.Entities.Catalog;

namespace MiPos.Application.Inventory.Interfaces;

public interface IInventoryService
{
    Task UpdateProductInventoryAsync(Product product, Guid? branchId, bool? tracksInventory, decimal? quantity,
        CancellationToken cancellationToken);

    Task<PagedResponse<InventoryProductResponse>> GetInventoryAsync(Guid businessId, Guid branchId,
        InventoryPageRequest request, CancellationToken cancellationToken);

    Task<PagedResponse<InventoryMovementResponse>> GetInventoryMovementsAsync(Guid businessId, Guid branchId, Guid productId,
        InventoryPageRequest request, CancellationToken cancellationToken);

    Task<InventoryMovementResponse> CreateInventoryMovementAsync(Guid businessId, Guid branchId, Guid productId,
        CreateInventoryMovementRequest request, CancellationToken cancellationToken);
}
