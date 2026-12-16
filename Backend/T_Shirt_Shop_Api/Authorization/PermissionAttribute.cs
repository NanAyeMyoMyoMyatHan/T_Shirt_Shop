using Microsoft.AspNetCore.Authorization;

namespace T_Shirt_Shop_Api.Authorization;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true, Inherited = true)]
public sealed class PermissionAttribute : AuthorizeAttribute
{
    public const string PolicyPrefix = "Permission:";

    public PermissionAttribute(string permissionCode)
    {
        PermissionCode = permissionCode;
        Policy = $"{PolicyPrefix}{permissionCode}";
    }

    public string PermissionCode { get; }
}
