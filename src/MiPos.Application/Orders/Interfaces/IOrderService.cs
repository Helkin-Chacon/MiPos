using MiPos.Application.Orders.Requests;
using MiPos.Application.Orders.Responses;

namespace MiPos.Application.Orders.Interfaces;

public interface IOrderService
{
    Task<OrderResponse> CreateOrderAsync(Guid businessId, Guid branchId, CreateOrderRequest request,
        CancellationToken cancellationToken);
}
