using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiPos.Api.Responses;
using MiPos.Application.Catalog.Interfaces;
using MiPos.Application.Catalog.Requests;
using MiPos.Application.Catalog.Responses;
using MiPos.Application.Common.Interfaces;
using MiPos.Application.Common.Responses;
using MiPos.Domain.Constants.Identity;

namespace MiPos.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/combos")]
public class CombosController(IProductService service, IRequestContext requestContext) : ControllerBase
{
    [HttpGet]
    [EndpointName("GetCombos")]
    public async Task<ActionResult<ApiResponse<PagedResponse<ProductResponse>>>> GetCombos(
        [FromQuery] ProductListRequest request, [FromHeader(Name = "X-Branch-Id")] Guid? branchId, CancellationToken cancellationToken)
    {
        var combos = await service.GetCombosAsync(requestContext.BusinessId, branchId, request, cancellationToken);
        return Ok(new ApiResponse<PagedResponse<ProductResponse>> { Data = combos });
    }

    [HttpGet("{comboId:guid}")]
    [EndpointName("GetComboById")]
    public async Task<ActionResult<ApiResponse<ComboResponse>>> GetComboById(
        Guid comboId, [FromHeader(Name = "X-Branch-Id")] Guid? branchId, CancellationToken cancellationToken)
    {
        var combo = await service.GetComboAsync(requestContext.BusinessId, branchId, comboId, cancellationToken);
        return Ok(new ApiResponse<ComboResponse> { Data = combo });
    }

    [Authorize(Policy = PermissionCodes.CatalogAccess)]
    [HttpPost]
    [EndpointName("CreateCombo")]
    public async Task<ActionResult<ApiResponse<ComboResponse>>> CreateCombo(
        CreateComboRequest request, [FromHeader(Name = "X-Branch-Id")] Guid? branchId, CancellationToken cancellationToken)
    {
        var combo = await service.CreateComboAsync(requestContext.BusinessId, branchId, request, cancellationToken);
        return CreatedAtAction(nameof(GetComboById), new { comboId = combo.Product.Id },
            new ApiResponse<ComboResponse> { Data = combo });
    }

    [Authorize(Policy = PermissionCodes.CatalogAccess)]
    [HttpPut("{comboId:guid}")]
    [EndpointName("UpdateCombo")]
    public async Task<ActionResult<ApiResponse<ComboResponse>>> UpdateCombo(
        Guid comboId, UpdateComboRequest request, [FromHeader(Name = "X-Branch-Id")] Guid? branchId, CancellationToken cancellationToken)
    {
        var combo = await service.UpdateComboAsync(requestContext.BusinessId, branchId, comboId, request, cancellationToken);
        return Ok(new ApiResponse<ComboResponse> { Data = combo });
    }
}
