using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using T_Shirt_Shop_Domain.Features.Admin.Auth;
using T_Shirt_Shop_Model.Features.Auth;
using T_Shirt_Shop_Shared;

namespace T_Shirt_Shop_Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ILogger<AuthController> _logger;

    public AuthController(IAuthService authService, ILogger<AuthController> logger)
    {
        _authService = authService;
        _logger = logger;
    }

    [AllowAnonymous]
    [EnableRateLimiting("AuthLoginPolicy")]
    [HttpPost("login")]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequestModel request,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "[T_Shirt_Shop_Api] Login => Login request received. Username={Username}",
            request?.Username?.Trim() ?? string.Empty);

        var result = await _authService.LoginAsync(request!, cancellationToken);
        return this.ToActionResult(result);
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(
        [FromBody] LogoutRequestModel request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetAuthenticatedUserId();
        var jti = User.GetTokenJti();
        var expiresAt = User.GetTokenExpiryUtc();

        if (userId <= 0 || string.IsNullOrWhiteSpace(jti))
        {
            return Unauthorized(Result<LogoutResponseModel>.UnauthorizedError("Authentication token is invalid."));
        }

        _logger.LogInformation(
            "[T_Shirt_Shop_Api] Logout => Logout request received. UserId={UserId}",
            userId);

        var result = await _authService.LogoutAsync(userId, jti, expiresAt, cancellationToken);
        return this.ToActionResult(result);
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> Me(
        [FromQuery] GetCurrentAdminRequestModel request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetAuthenticatedUserId();
        if (userId <= 0)
        {
            return Unauthorized(Result<GetCurrentAdminResponseModel>.UnauthorizedError("Authentication token is invalid."));
        }

        var result = await _authService.GetCurrentAdminAsync(userId, cancellationToken);
        return this.ToActionResult(result);
    }

    [Authorize]
    [HttpGet("permissions")]
    public async Task<IActionResult> Permissions(
        [FromQuery] GetCurrentPermissionsRequestModel request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetAuthenticatedUserId();
        if (userId <= 0)
        {
            return Unauthorized(Result<GetCurrentPermissionsResponseModel>.UnauthorizedError("Authentication token is invalid."));
        }

        var result = await _authService.GetCurrentPermissionsAsync(userId, cancellationToken);
        return this.ToActionResult(result);
    }
}
