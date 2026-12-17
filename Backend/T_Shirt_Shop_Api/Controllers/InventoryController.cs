using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using T_Shirt_Shop_Api.Authorization;
using T_Shirt_Shop_Domain.Features.Admin.Inventory;
using T_Shirt_Shop_Model.Features.Inventory;

namespace T_Shirt_Shop_Api.Controllers;

[ApiController]
[Authorize]
[Route("api/admin/inventory")]
public sealed class InventoryController : ControllerBase
{
    private readonly IInventoryService _inventoryService;

    public InventoryController(IInventoryService inventoryService)
    {
        _inventoryService = inventoryService;
    }

    [Permission("INVENTORY_VIEW")]
    [HttpGet]
    public async Task<IActionResult> GetPagedList(
        [FromQuery] GetInventoryPagedListRequestModel request,
        CancellationToken cancellationToken)
    {
        var result = await _inventoryService.GetInventoryPagedListAsync(request, cancellationToken);
        return this.ToActionResult(result);
    }

    [Permission("INVENTORY_EDIT")]
    [HttpPost("adjust")]
    public async Task<IActionResult> AdjustStock(
        [FromBody] AdjustStockRequestModel request,
        CancellationToken cancellationToken)
    {
        var actingUserId = User.GetAuthenticatedUserId();
        var result = await _inventoryService.AdjustStockAsync(request, actingUserId, cancellationToken);
        return this.ToActionResult(result);
    }

    [Permission("INVENTORY_VIEW")]
    [HttpGet("movements")]
    public async Task<IActionResult> GetMovements(
        [FromQuery] GetStockMovementsPagedListRequestModel request,
        CancellationToken cancellationToken)
    {
        var result = await _inventoryService.GetStockMovementsAsync(request, cancellationToken);
        return this.ToActionResult(result);
    }
}
