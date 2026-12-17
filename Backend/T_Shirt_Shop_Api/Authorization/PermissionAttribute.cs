using Microsoft.AspNetCore.Authorization;

namespace T_Shirt_Shop_Api.Authorization;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true, Inherited = true)]
public sealed class PermissionAttribute : AuthorizeAttribute
{
    public const string PolicyPrefix = "Permission:";

    public PermissionAttribute(params string[] permissionCodes)
    {
        var normalizedCodes = (permissionCodes ?? Array.Empty<string>())
            .Where(code => !string.IsNullOrWhiteSpace(code))
            .Select(code => code.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        PermissionCodes = normalizedCodes;
        PermissionCode = normalizedCodes.FirstOrDefault() ?? string.Empty;
        Policy = $"{PolicyPrefix}{string.Join(',', normalizedCodes)}";
    }

    public string PermissionCode { get; }

    public IReadOnlyList<string> PermissionCodes { get; }
}
