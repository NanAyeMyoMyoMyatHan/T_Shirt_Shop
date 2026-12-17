using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using T_Shirt_Shop_Domain.Features.Admin.Auth;

namespace T_Shirt_Shop_Api.Authorization;

public sealed class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
{
    private readonly IAuthService _authService;
    private readonly ILogger<PermissionAuthorizationHandler> _logger;

    public PermissionAuthorizationHandler(
        IAuthService authService,
        ILogger<PermissionAuthorizationHandler> logger)
    {
        _authService = authService;
        _logger = logger;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        var userIdClaim = context.User.FindFirstValue(ClaimTypes.NameIdentifier)
                          ?? context.User.FindFirstValue("user_id")
                          ?? context.User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (!int.TryParse(userIdClaim, out var userId) || userId <= 0 || requirement.PermissionCodes.Count == 0)
        {
            return;
        }

        foreach (var code in requirement.PermissionCodes)
        {
            if (await _authService.HasPermissionAsync(userId, code))
            {
                context.Succeed(requirement);
                return;
            }
        }

        _logger.LogWarning(
            "[T_Shirt_Shop_Api] HandleRequirementAsync => Permission denied. UserId={UserId}, RequiredPermissions={Permissions}",
            userId,
            string.Join(',', requirement.PermissionCodes));
    }
}
