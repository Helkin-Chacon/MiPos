using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiPos.Api.Operations;
using MiPos.Api.Responses;
using MiPos.Application.Payments.Interfaces;
using MiPos.Application.Payments.Requests;
using MiPos.Application.Payments.Responses;

namespace MiPos.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/orders/{orderId:guid}/payments")]
[OperationHeaders(BranchHeader.Required)]
public class PaymentsController(IPaymentsService payments, OperationContext operationContext) : ControllerBase
{
    [HttpPost]
    [EndpointName("PayOrder")]
    public async Task<ActionResult<ApiResponse<PayOrderResponse>>> PayOrder(
        Guid orderId, PayOrderRequest request, CancellationToken cancellationToken)
    {
        var result = await payments.PayOrderAsync(operationContext.RequireBusinessId(), operationContext.RequireBranchId(),
            orderId, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, new ApiResponse<PayOrderResponse> { Data = result });
    }
}
