using System.ComponentModel.DataAnnotations;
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
[Route("api/v1/products")]
public class ProductsController(IProductService service, IRequestContext requestContext) : ControllerBase
{
    [HttpGet]
    [EndpointName("GetProducts")]
    public async Task<ActionResult<ApiResponse<PagedResponse<ProductResponse>>>> GetProducts(
        [FromQuery] ProductListRequest request, CancellationToken cancellationToken)
    {
        var products = await service.GetProductsAsync(requestContext.BusinessId, request, cancellationToken);
        return Ok(new ApiResponse<PagedResponse<ProductResponse>> { Data = products });
    }

    [HttpGet("{productId:guid}")]
    [EndpointName("GetProductById")]
    public async Task<ActionResult<ApiResponse<ProductResponse>>> GetProductById(
        Guid productId, CancellationToken cancellationToken)
    {
        var product = await service.GetProductAsync(requestContext.BusinessId, productId, cancellationToken);
        return Ok(new ApiResponse<ProductResponse> { Data = product });
    }

    [HttpGet("by-barcode")]
    [EndpointName("GetProductByBarcode")]
    public async Task<ActionResult<ApiResponse<ProductResponse>>> GetProductByBarcode(
        [FromQuery, Required, StringLength(100)] string barcode, CancellationToken cancellationToken)
    {
        var product = await service.GetProductByBarcodeAsync(requestContext.BusinessId, barcode, cancellationToken);
        return Ok(new ApiResponse<ProductResponse> { Data = product });
    }

    [Authorize(Policy = PermissionCodes.CatalogAccess)]
    [HttpPost]
    [EndpointName("CreateProduct")]
    public async Task<ActionResult<ApiResponse<ProductResponse>>> CreateProduct(
        CreateProductRequest request, CancellationToken cancellationToken)
    {
        var product = await service.CreateProductAsync(requestContext.BusinessId, request, cancellationToken);
        return CreatedAtAction(nameof(GetProductById), new { productId = product.Id },
            new ApiResponse<ProductResponse> { Data = product });
    }

    [Authorize(Policy = PermissionCodes.CatalogAccess)]
    [HttpPut("{productId:guid}")]
    [EndpointName("UpdateProduct")]
    public async Task<ActionResult<ApiResponse<ProductResponse>>> UpdateProduct(
        Guid productId, UpdateProductRequest request, CancellationToken cancellationToken)
    {
        var product = await service.UpdateProductAsync(requestContext.BusinessId, productId, request, cancellationToken);
        return Ok(new ApiResponse<ProductResponse> { Data = product });
    }
}
