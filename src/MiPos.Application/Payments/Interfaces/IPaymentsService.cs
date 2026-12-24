using MiPos.Application.Payments.Requests;
using MiPos.Application.Payments.Responses;

namespace MiPos.Application.Payments.Interfaces;

public interface IPaymentsService
{
    Task<PayOrderResponse> PayOrderAsync(Guid businessId, Guid branchId, Guid orderId,
        PayOrderRequest request, CancellationToken cancellationToken);
}
