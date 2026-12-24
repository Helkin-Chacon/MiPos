using MiPos.Application.Orders.Requests;
using MiPos.Application.Orders.Responses;

namespace MiPos.Application.Orders.Interfaces;

public interface IOrderService
{
    Task<OrderResponse> CreateOrderAsync(Guid businessId, Guid branchId, CreateOrderRequest request, DateTime addedAt,
        CancellationToken cancellationToken);

    Task<OrderResponse> AddOrderItemAsync(Guid businessId, Guid branchId, Guid orderId,
        CreateOrderItemRequest request, DateTime addedAt, CancellationToken cancellationToken);

    Task<OrderResponse> RemoveOrderItemAsync(Guid businessId, Guid branchId, Guid orderId, Guid itemId,
        CancellationToken cancellationToken);

    Task<OrderResponse> EditOrderItemAsync(Guid businessId, Guid branchId, Guid orderId, Guid itemId,
        EditOrderItemRequest request, CancellationToken cancellationToken);

    Task<OrderResponse> SetOrderTakeawayAsync(Guid businessId, Guid branchId, Guid orderId,
        SetOrderTakeawayRequest request, CancellationToken cancellationToken);

    Task<OrderResponse> CancelOrderAsync(Guid businessId, Guid branchId, Guid orderId, CancellationToken cancellationToken);
}
