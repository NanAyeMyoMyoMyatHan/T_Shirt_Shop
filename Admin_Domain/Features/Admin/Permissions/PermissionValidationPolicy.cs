using Admin_Model.Features.Permissions;
using T_Shirt_Shop_Shared;

namespace Admin_Domain.Features.Admin.Permissions;

public sealed class PermissionValidationPolicy
{
    public const string AdminRoleName = "Admin";
    public const string StaffRoleName = "Staff";

    public static bool IsManageableRoleName(string? roleName)
    {
        var normalizedRoleName = roleName?.Trim();

        return string.Equals(normalizedRoleName, AdminRoleName, StringComparison.OrdinalIgnoreCase)
               || string.Equals(normalizedRoleName, StaffRoleName, StringComparison.OrdinalIgnoreCase);
    }

    public Result<bool> ValidateManageableRole(string? roleName)
    {
        try
        {
            if (!IsManageableRoleName(roleName))
            {
                return Result<bool>.ValidationError(
                    "Permissions can only be managed for the Staff and Admin roles.");
            }

            return Result<bool>.Success(true);
        }
        catch
        {
            return Result<bool>.SystemError("Could not validate the selected role.");
        }
    }

    public Result<bool> ValidateUpdate(UpdateRolePermissionsRequestModel? request)
    {
        try
        {
            if (request is null || request.RoleId <= 0)
            {
                return Result<bool>.ValidationError("Please select a valid role.");
            }

            if (request.PermissionIds is null)
            {
                return Result<bool>.ValidationError("Permission selection list is required.");
            }

            if (request.PermissionIds.Any(id => id <= 0))
            {
                return Result<bool>.ValidationError("Selected permissions contain an invalid identifier.");
            }

            return Result<bool>.Success(true);
        }
        catch
        {
            return Result<bool>.SystemError("Could not validate role permission details.");
        }
    }
}
