using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiPos.Api.Operations;
using MiPos.Api.Responses;
using MiPos.Application.Common.Interfaces;
using MiPos.Application.Identity.Interfaces;
using MiPos.Application.Organization.Interfaces;
using MiPos.Application.Organization.Requests;
using MiPos.Application.Organization.Responses;
using MiPos.Domain.Constants.Identity;

namespace MiPos.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/branches")]
[OperationHeaders]
public class BranchesController(IBranchService service, IUserService users, OperationContext operationContext,
    IRequestContext requestContext) : ControllerBase
{
    [HttpGet]
    [EndpointName("GetBranchesByBusinessId")]
    [OperationHeaders(BranchHeader.Optional)]
    public async Task<ActionResult<ApiResponse<List<BranchResponse>>>> GetBranchesByBusinessId(
        CancellationToken cancellationToken)
    {
        var businessId = operationContext.RequireBusinessId();
        var isSuperAdmin = await users.IsSuperAdminAsync(cancellationToken);
        var branches = await service.GetBranchesByBusinessIdAsync(
            businessId, isSuperAdmin ? null : operationContext.RequireBranchId(),
            includeOpenCashRegisterSessions: isSuperAdmin && businessId == requestContext.BusinessId, cancellationToken);
        return Ok(new ApiResponse<List<BranchResponse>> { Data = branches });
    }

    [HttpGet("{branchId:guid}")]
    [EndpointName("GetBranchById")]
    public async Task<ActionResult<ApiResponse<BranchResponse>>> GetBranchById(
        Guid branchId, CancellationToken cancellationToken)
    {
        var branch = await service.GetBranchByIdAsync(operationContext.RequireBusinessId(), branchId, cancellationToken);
        return Ok(new ApiResponse<BranchResponse> { Data = branch });
    }

    [Authorize(Policy = PermissionCodes.SuperAdminNeeded)]
    [HttpPost]
    [EndpointName("CreateBranch")]
    public async Task<ActionResult<ApiResponse<BranchResponse>>> CreateBranch(
        CreateBranchRequest request, CancellationToken cancellationToken)
    {
        var branch = await service.CreateBranchAsync(operationContext.RequireBusinessId(), request, cancellationToken);
        return CreatedAtAction(nameof(GetBranchById), new { branchId = branch.Id },
            new ApiResponse<BranchResponse> { Data = branch });
    }

    [Authorize(Policy = PermissionCodes.SuperAdminNeeded)]
    [HttpPut("{branchId:guid}")]
    [EndpointName("UpdateBranch")]
    public async Task<ActionResult<ApiResponse<BranchResponse>>> UpdateBranch(
        Guid branchId, UpdateBranchRequest request, CancellationToken cancellationToken)
    {
        var result = await service.UpdateBranchAsync(operationContext.RequireBusinessId(), branchId, request, cancellationToken);
        return Ok(new ApiResponse<BranchResponse> { Data = result });
    }
}
