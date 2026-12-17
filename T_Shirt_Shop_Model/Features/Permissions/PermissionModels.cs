using T_Shirt_Shop_Model.Features.Users;

namespace T_Shirt_Shop_Model.Features.Permissions;

public sealed class GetRolePermissionsRequestModel
{
    public int RoleId { get; set; }
}

public sealed class RolePermissionItemModel
{
    public int PermissionId { get; set; }

    public string PermissionCode { get; set; } = string.Empty;

    public string PermissionName { get; set; } = string.Empty;

    public string ModuleName { get; set; } = string.Empty;

    public bool IsAssigned { get; set; }
}

public sealed class GetRolePermissionsResponseModel
{
    public IReadOnlyList<RoleOptionModel> Roles { get; set; } = Array.Empty<RoleOptionModel>();

    public int SelectedRoleId { get; set; }

    public string SelectedRoleName { get; set; } = string.Empty;

    public string? SelectedRoleDescription { get; set; }

    public bool IsAdminAccess { get; set; }

    public IReadOnlyList<RolePermissionItemModel> Permissions { get; set; } = Array.Empty<RolePermissionItemModel>();
}

public sealed class UpdateRolePermissionsRequestModel
{
    public int RoleId { get; set; }

    public IReadOnlyList<int> PermissionIds { get; set; } = Array.Empty<int>();
}

public sealed class UpdateRolePermissionsResponseModel
{
    public int RoleId { get; set; }

    public string RoleName { get; set; } = string.Empty;

    public int AssignedCount { get; set; }

    public IReadOnlyList<string> AssignedPermissionCodes { get; set; } = Array.Empty<string>();
}
