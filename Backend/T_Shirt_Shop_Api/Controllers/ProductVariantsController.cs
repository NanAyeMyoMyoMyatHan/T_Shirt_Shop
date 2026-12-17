using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using T_Shirt_Shop_Api.Authorization;
using T_Shirt_Shop_Domain.Features.Admin.ProductVariant;
using T_Shirt_Shop_Model.Features.ProductVariants;

namespace T_Shirt_Shop_Api.Controllers;

[ApiController]
[Authorize]
[Route("api/admin/variants")]
public sealed class ProductVariantsController : ControllerBase
{
    private readonly IProductVariantService _variantService;

    public ProductVariantsController(IProductVariantService variantService)
    {
        _variantService = variantService;
    }

    [Permission("PRODUCT_VIEW", "PRODUCT_EDIT")]
    [HttpGet]
    public async Task<IActionResult> GetByProduct(
        [FromQuery] GetProductVariantsByProductRequestModel request,
        CancellationToken cancellationToken)
    {
        var result = await _variantService.GetByProductIdAsync(request.ProductId, cancellationToken);
        return this.ToActionResult(result);
    }

    [Permission("PRODUCT_CREATE", "PRODUCT_EDIT")]
    [HttpPost("bulk")]
    public async Task<IActionResult> BulkCreate(
        [FromBody] BulkCreateProductVariantsRequestModel request,
        CancellationToken cancellationToken)
    {
        var actingUserId = User.GetAuthenticatedUserId();
        var result = await _variantService.BulkCreateAsync(request, actingUserId, cancellationToken);
        return this.ToActionResult(result);
    }

    [Permission("PRODUCT_EDIT")]
    [HttpPut]
    public async Task<IActionResult> Update(
        [FromBody] UpdateProductVariantRequestModel request,
        CancellationToken cancellationToken)
    {
        var result = await _variantService.UpdateAsync(request, cancellationToken);
        return this.ToActionResult(result);
    }

    [Permission("PRODUCT_DELETE", "PRODUCT_EDIT")]
    [HttpPost("delete")]
    public async Task<IActionResult> Delete(
        [FromBody] DeleteProductVariantRequestModel request,
        CancellationToken cancellationToken)
    {
        var actingUserId = User.GetAuthenticatedUserId();
        var result = await _variantService.DeleteAsync(request, actingUserId, cancellationToken);
        return this.ToActionResult(result);
    }
}
