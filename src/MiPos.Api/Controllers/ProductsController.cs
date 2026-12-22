using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiPos.Api.Operations;
using MiPos.Api.Responses;
using MiPos.Application.Catalog.Interfaces;
using MiPos.Application.Catalog.Requests;
using MiPos.Application.Catalog.Responses;
using MiPos.Application.Common.Responses;
using MiPos.Domain.Constants.Identity;

namespace MiPos.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/products")]
[OperationHeaders(BranchHeader.Optional)]
public class ProductsController(IProductService service, OperationContext operationContext) : ControllerBase
{
    [HttpGet]
    [EndpointName("GetProducts")]
    public async Task<ActionResult<ApiResponse<PagedResponse<ProductResponse>>>> GetProducts(
        [FromQuery] ProductListRequest request, CancellationToken cancellationToken)
    {
        var products = await service.GetProductsAsync(operationContext.RequireBusinessId(), operationContext.BranchId, request, cancellationToken);
        return Ok(new ApiResponse<PagedResponse<ProductResponse>> { Data = products });
    }

    [HttpGet("sellable")]
    [OperationHeaders(BranchHeader.Required)]
    [EndpointName("GetSellableProducts")]
    public async Task<ActionResult<ApiResponse<List<SellableCategoryResponse>>>> GetSellableProducts(
        [FromQuery] string? search, [FromQuery] Guid? categoryId, CancellationToken cancellationToken)
    {
        var categories = await service.GetSellableProductsAsync(operationContext.RequireBusinessId(),
            operationContext.RequireBranchId(), search, categoryId, cancellationToken);
        return Ok(new ApiResponse<List<SellableCategoryResponse>> { Data = categories });
    }

    [HttpGet("{productId:guid}")]
    [EndpointName("GetProductById")]
    public async Task<ActionResult<ApiResponse<ProductResponse>>> GetProductById(
        Guid productId, CancellationToken cancellationToken)
    {
        var product = await service.GetProductAsync(operationContext.RequireBusinessId(), operationContext.BranchId, productId, cancellationToken);
        return Ok(new ApiResponse<ProductResponse> { Data = product });
    }

    [HttpGet("by-barcode")]
    [EndpointName("GetProductByBarcode")]
    public async Task<ActionResult<ApiResponse<ProductResponse>>> GetProductByBarcode(
        [FromQuery, Required, StringLength(100)] string barcode, CancellationToken cancellationToken)
    {
        var product = await service.GetProductByBarcodeAsync(operationContext.RequireBusinessId(), operationContext.BranchId, barcode, cancellationToken);
        return Ok(new ApiResponse<ProductResponse> { Data = product });
    }

    [HttpPost("images")]
    [EndpointName("GetProductImages")]
    public async Task<ActionResult<ApiResponse<List<ProductImageResponse>>>> GetProductImages(
        GetProductImagesRequest request, CancellationToken cancellationToken)
    {
        var images = await service.GetProductImagesAsync(operationContext.RequireBusinessId(), request.ProductIds,
            cancellationToken);
        return Ok(new ApiResponse<List<ProductImageResponse>> { Data = images });
    }

    [Authorize(Policy = PermissionCodes.CatalogAccess)]
    [HttpPost]
    [EndpointName("CreateProduct")]
    public async Task<ActionResult<ApiResponse<ProductResponse>>> CreateProduct(
        CreateProductRequest request, CancellationToken cancellationToken)
    {
        var product = await service.CreateProductAsync(operationContext.RequireBusinessId(), operationContext.BranchId, request, cancellationToken);
        return CreatedAtAction(nameof(GetProductById), new { productId = product.Id },
            new ApiResponse<ProductResponse> { Data = product });
    }

    [Authorize(Policy = PermissionCodes.CatalogAccess)]
    [HttpPut("{productId:guid}")]
    [EndpointName("UpdateProduct")]
    public async Task<ActionResult<ApiResponse<ProductResponse>>> UpdateProduct(
        Guid productId, UpdateProductRequest request, CancellationToken cancellationToken)
    {
        var product = await service.UpdateProductAsync(operationContext.RequireBusinessId(), operationContext.BranchId, productId, request, cancellationToken);
        return Ok(new ApiResponse<ProductResponse> { Data = product });
    }
}
