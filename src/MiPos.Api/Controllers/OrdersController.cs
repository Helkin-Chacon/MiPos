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
    [OperationHeaders(BranchHeader.Required, requiresDeviceDateTime: true)]
    [EndpointName("CreateOrder")]
    public async Task<ActionResult<ApiResponse<OrderResponse>>> CreateOrder(
        CreateOrderRequest request, CancellationToken cancellationToken)
    {
        var order = await orders.CreateOrderAsync(operationContext.RequireBusinessId(),
            operationContext.RequireBranchId(), request, operationContext.RequireDeviceDateTime(), cancellationToken);
        return StatusCode(StatusCodes.Status201Created, new ApiResponse<OrderResponse> { Data = order });
    }

    [HttpPost("{orderId:guid}/items")]
    [OperationHeaders(BranchHeader.Required, requiresDeviceDateTime: true)]
    [EndpointName("AddOrderItem")]
    public async Task<ActionResult<ApiResponse<OrderResponse>>> AddOrderItem(
        Guid orderId, CreateOrderItemRequest request, CancellationToken cancellationToken)
    {
        var order = await orders.AddOrderItemAsync(operationContext.RequireBusinessId(), operationContext.RequireBranchId(),
            orderId, request, operationContext.RequireDeviceDateTime(), cancellationToken);
        return Ok(new ApiResponse<OrderResponse> { Data = order });
    }

    [HttpDelete("{orderId:guid}/items/{itemId:guid}")]
    [EndpointName("RemoveOrderItem")]
    public async Task<ActionResult<ApiResponse<OrderResponse>>> RemoveOrderItem(
        Guid orderId, Guid itemId, CancellationToken cancellationToken)
    {
        var order = await orders.RemoveOrderItemAsync(operationContext.RequireBusinessId(), operationContext.RequireBranchId(),
            orderId, itemId, cancellationToken);
        return Ok(new ApiResponse<OrderResponse> { Data = order });
    }

    [HttpPatch("{orderId:guid}/items/{itemId:guid}")]
    [EndpointName("EditOrderItem")]
    public async Task<ActionResult<ApiResponse<OrderResponse>>> EditOrderItem(Guid orderId, Guid itemId,
        EditOrderItemRequest request, CancellationToken cancellationToken)
    {
        var order = await orders.EditOrderItemAsync(operationContext.RequireBusinessId(), operationContext.RequireBranchId(),
            orderId, itemId, request, cancellationToken);
        return Ok(new ApiResponse<OrderResponse> { Data = order });
    }

    [HttpPatch("{orderId:guid}/takeaway")]
    [EndpointName("SetOrderTakeaway")]
    public async Task<ActionResult<ApiResponse<OrderResponse>>> SetOrderTakeaway(Guid orderId,
        SetOrderTakeawayRequest request, CancellationToken cancellationToken)
    {
        var order = await orders.SetOrderTakeawayAsync(operationContext.RequireBusinessId(), operationContext.RequireBranchId(),
            orderId, request, cancellationToken);
        return Ok(new ApiResponse<OrderResponse> { Data = order });
    }

    [HttpDelete("{orderId:guid}")]
    [EndpointName("CancelOrder")]
    public async Task<ActionResult<ApiResponse<OrderResponse>>> CancelOrder(Guid orderId, CancellationToken cancellationToken)
    {
        var order = await orders.CancelOrderAsync(operationContext.RequireBusinessId(), operationContext.RequireBranchId(),
            orderId, cancellationToken);
        return Ok(new ApiResponse<OrderResponse> { Data = order });
    }
}
