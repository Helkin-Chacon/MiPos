using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiPos.Api.Operations;
using MiPos.Api.Responses;
using MiPos.Application.Orders.Interfaces;
using MiPos.Application.Orders.Requests;
using MiPos.Application.Orders.Responses;

namespace MiPos.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/orders")]
[OperationHeaders(BranchHeader.Required)]
public class OrdersController(IOrderService orders, OperationContext operationContext) : ControllerBase
{
    [HttpPost]
    [EndpointName("CreateOrder")]
    public async Task<ActionResult<ApiResponse<OrderResponse>>> CreateOrder(
        CreateOrderRequest request, CancellationToken cancellationToken)
    {
        var order = await orders.CreateOrderAsync(operationContext.RequireBusinessId(),
            operationContext.RequireBranchId(), request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, new ApiResponse<OrderResponse> { Data = order });
    }
}
