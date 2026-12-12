using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiPos.Api.Responses;
using MiPos.Application.Catalog.Interfaces;
using MiPos.Application.Catalog.Requests;
using MiPos.Application.Catalog.Responses;
using MiPos.Application.Common.Interfaces;

namespace MiPos.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/categories")]
public class CategoriesController(ICategoryService service, IRequestContext requestContext) : ControllerBase
{
    [HttpGet]
    [EndpointName("GetCategories")]
    public async Task<ActionResult<ApiResponse<List<CategoryResponse>>>> GetCategories(
        [FromQuery] bool? isActive, CancellationToken cancellationToken)
    {
        var categories = await service.GetCategoriesAsync(requestContext.BusinessId, isActive, cancellationToken);
        return Ok(new ApiResponse<List<CategoryResponse>> { Data = categories });
    }

    [HttpGet("{categoryId:guid}")]
    [EndpointName("GetCategory")]
    public async Task<ActionResult<ApiResponse<CategoryResponse>>> GetCategory(
        Guid categoryId, CancellationToken cancellationToken)
    {
        var category = await service.GetCategoryAsync(requestContext.BusinessId, categoryId, cancellationToken);
        return Ok(new ApiResponse<CategoryResponse> { Data = category });
    }

    [HttpPost]
    [EndpointName("CreateCategory")]
    public async Task<ActionResult<ApiResponse<CategoryResponse>>> CreateCategory(
        CreateCategoryRequest request, CancellationToken cancellationToken)
    {
        var category = await service.CreateCategoryAsync(requestContext.BusinessId, request, cancellationToken);
        return CreatedAtAction(nameof(GetCategory), new { categoryId = category.Id },
            new ApiResponse<CategoryResponse> { Data = category });
    }

    [HttpPut("{categoryId:guid}")]
    [EndpointName("UpdateCategory")]
    public async Task<ActionResult<ApiResponse<CategoryResponse>>> UpdateCategory(
        Guid categoryId, UpdateCategoryRequest request, CancellationToken cancellationToken)
    {
        var category = await service.UpdateCategoryAsync(requestContext.BusinessId, categoryId, request, cancellationToken);
        return Ok(new ApiResponse<CategoryResponse> { Data = category });
    }
}
