using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Customer_Domain.Features.Customer.Catalog;
using Customer_Model.Features.Catalog;

namespace Customer_Api.Controllers;

[ApiController]
[Route("api/products")]
public sealed class CustomerProductsController : ControllerBase
{
    private readonly ICustomerCatalogService _catalogService;

    public CustomerProductsController(ICustomerCatalogService catalogService)
    {
        _catalogService = catalogService;
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> GetProducts(
        [FromQuery] GetCustomerProductsRequestModel request,
        CancellationToken cancellationToken)
    {
        var result = await _catalogService.GetProductsAsync(request, cancellationToken);
        return this.ToActionResult(result);
    }

    [AllowAnonymous]
    [HttpGet("best-sellers")]
    public async Task<IActionResult> GetBestSellingProducts(
        [FromQuery] GetBestSellingProductsRequestModel request,
        CancellationToken cancellationToken)
    {
        var result = await _catalogService.GetBestSellingProductsAsync(request, cancellationToken);
        return this.ToActionResult(result);
    }

    [AllowAnonymous]
    [HttpGet("{productId:int}")]
    public async Task<IActionResult> GetProductDetail(
        [FromRoute] int productId,
        [FromQuery] GetCustomerProductDetailRequestModel request,
        CancellationToken cancellationToken)
    {
        var result = await _catalogService.GetProductDetailAsync(productId, cancellationToken);
        return this.ToActionResult(result);
    }
}
