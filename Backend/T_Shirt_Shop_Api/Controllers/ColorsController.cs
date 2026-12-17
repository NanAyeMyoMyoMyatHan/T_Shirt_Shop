using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using T_Shirt_Shop_Api.Authorization;
using T_Shirt_Shop_Domain.Features.Admin.Color;
using T_Shirt_Shop_Model.Features.Colors;

namespace T_Shirt_Shop_Api.Controllers;

[ApiController]
[Authorize]
[Route("api/admin/colors")]
public sealed class ColorsController : ControllerBase
{
    private readonly IColorService _colorService;

    public ColorsController(IColorService colorService)
    {
        _colorService = colorService;
    }

    [Permission("PRODUCT_VIEW", "PRODUCT_CREATE", "PRODUCT_EDIT")]
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] GetColorsRequestModel request,
        CancellationToken cancellationToken)
    {
        var result = await _colorService.GetColorsAsync(cancellationToken);
        return this.ToActionResult(result);
    }

    [Permission("PRODUCT_CREATE", "PRODUCT_EDIT")]
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateColorRequestModel request,
        CancellationToken cancellationToken)
    {
        var result = await _colorService.CreateColorAsync(request, cancellationToken);
        return this.ToActionResult(result);
    }

    [Permission("PRODUCT_CREATE", "PRODUCT_EDIT")]
    [HttpPost("bulk")]
    public async Task<IActionResult> BulkCreate(
        [FromBody] BulkCreateColorsRequestModel request,
        CancellationToken cancellationToken)
    {
        var result = await _colorService.BulkCreateColorsAsync(request, cancellationToken);
        return this.ToActionResult(result);
    }
}
