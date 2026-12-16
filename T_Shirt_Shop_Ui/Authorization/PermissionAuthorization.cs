using System.Security.Claims;

namespace T_Shirt_Shop_Ui.Authorization;

public static class PermissionAuthorization
{
    public const string PermissionClaimType = "perm";

    public static bool HasPermission(this ClaimsPrincipal? user, string permissionCode)
    {
        if (user?.Identity?.IsAuthenticated != true || string.IsNullOrWhiteSpace(permissionCode))
        {
            return false;
        }

        return user.Claims.Any(claim =>
            claim.Type == PermissionClaimType
            && string.Equals(claim.Value, permissionCode, StringComparison.OrdinalIgnoreCase));
    }

    public static bool HasAnyPermission(this ClaimsPrincipal? user, params string[] permissionCodes)
    {
        if (user?.Identity?.IsAuthenticated != true || permissionCodes.Length == 0)
        {
            return false;
        }

        return permissionCodes.Any(code => user.HasPermission(code));
    }
}
