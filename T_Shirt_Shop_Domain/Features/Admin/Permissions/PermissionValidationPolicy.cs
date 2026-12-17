using T_Shirt_Shop_Model.Features.Permissions;
using T_Shirt_Shop_Shared;

namespace T_Shirt_Shop_Domain.Features.Admin.Permissions;

public sealed class PermissionValidationPolicy
{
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
