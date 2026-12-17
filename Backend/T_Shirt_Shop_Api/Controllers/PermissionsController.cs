using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using T_Shirt_Shop_Api.Authorization;
using T_Shirt_Shop_Domain.Features.Admin.Permissions;
using T_Shirt_Shop_Model.Features.Permissions;

namespace T_Shirt_Shop_Api.Controllers;

[ApiController]
[Authorize]
[Route("api/admin/permissions")]
public sealed class PermissionsController : ControllerBase
{
    private readonly IPermissionManagementService _permissionService;

    public PermissionsController(IPermissionManagementService permissionService)
    {
        _permissionService = permissionService;
    }

    [Permission("PERMISSION_VIEW", "PERMISSION_EDIT")]
    [HttpGet("role-matrix")]
    public async Task<IActionResult> GetRolePermissions(
        [FromQuery] GetRolePermissionsRequestModel request,
        CancellationToken cancellationToken)
    {
        var result = await _permissionService.GetRolePermissionsAsync(request, cancellationToken);
        return this.ToActionResult(result);
    }

    [Permission("PERMISSION_EDIT")]
    [HttpPut("role-matrix")]
    public async Task<IActionResult> UpdateRolePermissions(
        [FromBody] UpdateRolePermissionsRequestModel request,
        CancellationToken cancellationToken)
    {
        var result = await _permissionService.UpdateRolePermissionsAsync(request, cancellationToken);
        return this.ToActionResult(result);
    }
}
