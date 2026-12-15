using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiPos.Api.Responses;
using MiPos.Application.Common.Interfaces;
using MiPos.Application.Organization.Interfaces;
using MiPos.Application.Organization.Requests;
using MiPos.Application.Organization.Responses;

namespace MiPos.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/branches/{branchId:guid}/pos-settings")]
public class PosSettingsController(IBranchService service, IRequestContext requestContext) : ControllerBase
{
    [HttpGet]
    [EndpointName("GetPosSettings")]
    public async Task<ActionResult<ApiResponse<PosSettingsResponse>>> GetPosSettings(
        Guid branchId, CancellationToken cancellationToken)
    {
        var settings = await service.GetPosSettingsAsync(requestContext.BusinessId, branchId, cancellationToken);
        return Ok(new ApiResponse<PosSettingsResponse> { Data = settings });
    }

    [HttpPut]
    [EndpointName("UpdatePosSettings")]
    public async Task<ActionResult<ApiResponse<PosSettingsResponse>>> UpdatePosSettings(
        Guid branchId, UpdatePosSettingsRequest request, CancellationToken cancellationToken)
    {
        var settings = await service.UpdatePosSettingsAsync(requestContext.BusinessId, branchId, request, cancellationToken);
        return Ok(new ApiResponse<PosSettingsResponse> { Data = settings });
    }
}
