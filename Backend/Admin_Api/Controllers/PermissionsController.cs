using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Admin_Api.Authorization;
using Admin_Domain.Features.Admin.Permissions;
using Admin_Model.Features.Permissions;

namespace Admin_Api.Controllers;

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
