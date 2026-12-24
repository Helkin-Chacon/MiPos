using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiPos.Api.Responses;
using MiPos.Application.Common.Interfaces;
using MiPos.Application.Organization.Interfaces;
using MiPos.Application.Organization.Requests;
using MiPos.Application.Organization.Responses;
using MiPos.Domain.Constants.Identity;

namespace MiPos.Api.Controllers;

[ApiController]
[Route("api/v1/businesses")]
public class BusinessesController(IBusinessService service, IRequestContext requestContext) : ControllerBase
{
    [Authorize]
    [HttpGet("{businessId:guid}")]
    [EndpointName("GetBusinessById")]
    public async Task<ActionResult<ApiResponse<BusinessResponse>>> GetBusinessById(Guid businessId, CancellationToken cancellationToken)
    {
        if (businessId != requestContext.BusinessId)
        {
            return NotFound();
        }

        var business = await service.GetBusinessByIdAsync(businessId, cancellationToken);
        return Ok(new ApiResponse<BusinessResponse> { Data = business });
    }

    [HttpPost]
    [EndpointName("CreateBusiness")]
    public async Task<ActionResult<ApiResponse<CreateBusinessResponse>>> CreateBusiness(
        CreateBusinessRequest request, CancellationToken cancellationToken)
    {
        var result = await service.CreateBusinessAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetBusinessById), new { businessId = result.BusinessId },
            new ApiResponse<CreateBusinessResponse> { Data = result });
    }

    [Authorize(Policy = PermissionCodes.SuperAdminNeeded)]
    [HttpPut("{businessId:guid}")]
    [EndpointName("UpdateBusiness")]
    public async Task<ActionResult<ApiResponse<BusinessResponse>>> UpdateBusiness(
        Guid businessId, UpdateBusinessRequest request, CancellationToken cancellationToken)
    {
        if (businessId != requestContext.BusinessId)
        {
            return NotFound();
        }

        var result = await service.UpdateBusinessAsync(businessId, request, cancellationToken);
        return Ok(new ApiResponse<BusinessResponse> { Data = result });
    }
}
