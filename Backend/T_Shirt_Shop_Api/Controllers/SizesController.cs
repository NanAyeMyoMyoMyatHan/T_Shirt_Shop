using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using T_Shirt_Shop_Api.Authorization;
using T_Shirt_Shop_Domain.Features.Admin.Size;
using T_Shirt_Shop_Model.Features.Sizes;

namespace T_Shirt_Shop_Api.Controllers;

[ApiController]
[Authorize]
[Route("api/admin/sizes")]
public sealed class SizesController : ControllerBase
{
    private readonly ISizeService _sizeService;

    public SizesController(ISizeService sizeService)
    {
        _sizeService = sizeService;
    }

    [Permission("PRODUCT_VIEW", "PRODUCT_CREATE", "PRODUCT_EDIT")]
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] GetSizesRequestModel request,
        CancellationToken cancellationToken)
    {
        var result = await _sizeService.GetSizesAsync(cancellationToken);
        return this.ToActionResult(result);
    }
}
