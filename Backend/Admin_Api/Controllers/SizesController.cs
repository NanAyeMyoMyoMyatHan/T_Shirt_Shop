using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Admin_Api.Authorization;
using Admin_Domain.Features.Admin.Size;
using Admin_Model.Features.Sizes;

namespace Admin_Api.Controllers;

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
