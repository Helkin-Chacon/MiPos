using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiPos.Api.Operations;
using MiPos.Api.Responses;
using MiPos.Application.Organization.Interfaces;
using MiPos.Application.Organization.Requests;
using MiPos.Application.Organization.Responses;
using MiPos.Domain.Constants.Identity;

namespace MiPos.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/pos-settings")]
[OperationHeaders(BranchHeader.Required)]
public class PosSettingsController(IBranchService service, OperationContext operationContext) : ControllerBase
{
    [HttpGet]
    [EndpointName("GetPosSettings")]
    public async Task<ActionResult<ApiResponse<PosSettingsResponse>>> GetPosSettings(
        CancellationToken cancellationToken)
    {
        var settings = await service.GetPosSettingsAsync(
            operationContext.RequireBusinessId(), operationContext.RequireBranchId(), cancellationToken);
        return Ok(new ApiResponse<PosSettingsResponse> { Data = settings });
    }

    [Authorize(Policy = PermissionCodes.SettingsAccess)]
    [HttpPut]
    [EndpointName("UpdatePosSettings")]
    public async Task<ActionResult<ApiResponse<PosSettingsResponse>>> UpdatePosSettings(
        UpdatePosSettingsRequest request, CancellationToken cancellationToken)
    {
        var settings = await service.UpdatePosSettingsAsync(
            operationContext.RequireBusinessId(), operationContext.RequireBranchId(), request, cancellationToken);
        return Ok(new ApiResponse<PosSettingsResponse> { Data = settings });
    }
}
