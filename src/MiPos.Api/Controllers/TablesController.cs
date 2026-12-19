using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiPos.Api.Operations;
using MiPos.Api.Responses;
using MiPos.Application.RestaurantTables.Interfaces;
using MiPos.Application.RestaurantTables.Requests;
using MiPos.Application.RestaurantTables.Responses;
using MiPos.Domain.Constants.Identity;

namespace MiPos.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/tables")]
[OperationHeaders(BranchHeader.Required)]
public class TablesController(IRestaurantTableService tables, OperationContext operationContext) : ControllerBase
{
    [HttpGet]
    [EndpointName("GetTables")]
    public async Task<ActionResult<ApiResponse<List<RestaurantTableResponse>>>> GetTables(CancellationToken cancellationToken)
    {
        var result = await tables.GetTablesAsync(operationContext.RequireBusinessId(),
            operationContext.RequireBranchId(), cancellationToken);
        return Ok(new ApiResponse<List<RestaurantTableResponse>> { Data = result });
    }

    [HttpGet("operation")]
    [EndpointName("GetOperationTables")]
    public async Task<ActionResult<ApiResponse<List<OperationTableResponse>>>> GetOperationTables(CancellationToken cancellationToken)
    {
        var result = await tables.GetOperationTablesAsync(operationContext.RequireBusinessId(),
            operationContext.RequireBranchId(), cancellationToken);
        return Ok(new ApiResponse<List<OperationTableResponse>> { Data = result });
    }

    [HttpPost]
    [Authorize(Policy = PermissionCodes.SettingsAccess)]
    [EndpointName("CreateTables")]
    public async Task<ActionResult<ApiResponse<List<RestaurantTableResponse>>>> CreateTables(
        CreateRestaurantTablesRequest request, CancellationToken cancellationToken)
    {
        var result = await tables.CreateTablesAsync(operationContext.RequireBusinessId(),
            operationContext.RequireBranchId(), request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, new ApiResponse<List<RestaurantTableResponse>> { Data = result });
    }

    [HttpPut("{tableId:guid}")]
    [Authorize(Policy = PermissionCodes.SettingsAccess)]
    [EndpointName("UpdateTable")]
    public async Task<ActionResult<ApiResponse<RestaurantTableResponse>>> UpdateTable(
        Guid tableId, UpdateRestaurantTableRequest request, CancellationToken cancellationToken)
    {
        var result = await tables.UpdateTableAsync(operationContext.RequireBusinessId(),
            operationContext.RequireBranchId(), tableId, request, cancellationToken);
        return Ok(new ApiResponse<RestaurantTableResponse> { Data = result });
    }
}
