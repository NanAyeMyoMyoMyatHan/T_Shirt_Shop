using Microsoft.AspNetCore.Authorization;

namespace T_Shirt_Shop_Api.Authorization;

public sealed class PermissionRequirement : IAuthorizationRequirement
{
    public PermissionRequirement(params string[] permissionCodes)
    {
        PermissionCodes = (permissionCodes ?? Array.Empty<string>())
            .Where(code => !string.IsNullOrWhiteSpace(code))
            .Select(code => code.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        PermissionCode = PermissionCodes.FirstOrDefault() ?? string.Empty;
    }

    public string PermissionCode { get; }

    public IReadOnlyList<string> PermissionCodes { get; }
}
