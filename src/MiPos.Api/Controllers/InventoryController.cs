using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiPos.Api.Operations;
using MiPos.Api.Responses;
using MiPos.Application.Common.Responses;
using MiPos.Application.Inventory.Interfaces;
using MiPos.Application.Inventory.Requests;
using MiPos.Application.Inventory.Responses;
using MiPos.Domain.Constants.Identity;

namespace MiPos.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/inventory")]
[OperationHeaders(BranchHeader.Required)]
public class InventoryController(IInventoryService inventory, OperationContext operationContext) : ControllerBase
{
    [HttpGet]
    [EndpointName("GetInventory")]
    public async Task<ActionResult<ApiResponse<PagedResponse<InventoryProductResponse>>>> GetInventory(
        [FromQuery] InventoryPageRequest request, CancellationToken cancellationToken)
    {
        var result = await inventory.GetInventoryAsync(operationContext.RequireBusinessId(),
            operationContext.RequireBranchId(), request, cancellationToken);
        return Ok(new ApiResponse<PagedResponse<InventoryProductResponse>> { Data = result });
    }

    [HttpGet("{productId:guid}/movements")]
    [EndpointName("GetInventoryMovements")]
    public async Task<ActionResult<ApiResponse<PagedResponse<InventoryMovementResponse>>>> GetInventoryMovements(
        Guid productId, [FromQuery] InventoryPageRequest request, CancellationToken cancellationToken)
    {
        var result = await inventory.GetInventoryMovementsAsync(operationContext.RequireBusinessId(),
            operationContext.RequireBranchId(), productId, request, cancellationToken);
        return Ok(new ApiResponse<PagedResponse<InventoryMovementResponse>> { Data = result });
    }

    [HttpPost("{productId:guid}/movements")]
    [Authorize(Policy = PermissionCodes.CatalogAccess)]
    [EndpointName("CreateInventoryMovement")]
    public async Task<ActionResult<ApiResponse<InventoryMovementResponse>>> CreateInventoryMovement(
        Guid productId, CreateInventoryMovementRequest request, CancellationToken cancellationToken)
    {
        var result = await inventory.CreateInventoryMovementAsync(operationContext.RequireBusinessId(),
            operationContext.RequireBranchId(), productId, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, new ApiResponse<InventoryMovementResponse> { Data = result });
    }
}
