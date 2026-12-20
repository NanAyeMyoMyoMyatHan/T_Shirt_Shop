using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Customer_Domain.Features.Customer.Auth;
using Customer_Model.Features.Auth;
using T_Shirt_Shop_Shared;

namespace Customer_Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class CustomerAuthController : ControllerBase
{
    private readonly ICustomerAuthService _authService;
    private readonly ILogger<CustomerAuthController> _logger;

    public CustomerAuthController(
        ICustomerAuthService authService,
        ILogger<CustomerAuthController> logger)
    {
        _authService = authService;
        _logger = logger;
    }

    [AllowAnonymous]
    [EnableRateLimiting("AuthLoginPolicy")]
    [HttpPost("login")]
    public async Task<IActionResult> Login(
        [FromBody] CustomerLoginRequestModel request,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "[Customer_Api] Login => Customer login request received. Identifier={Identifier}",
            request?.UsernameOrEmail?.Trim() ?? string.Empty);

        var result = await _authService.LoginAsync(request!, cancellationToken);
        return this.ToActionResult(result);
    }

    [AllowAnonymous]
    [EnableRateLimiting("AuthLoginPolicy")]
    [HttpPost("register")]
    public async Task<IActionResult> Register(
        [FromBody] CustomerRegisterRequestModel request,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "[Customer_Api] Register => Customer registration request received. Username={Username}",
            request?.Username?.Trim() ?? string.Empty);

        var result = await _authService.RegisterAsync(request!, cancellationToken);
        return this.ToActionResult(result);
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(
        [FromBody] CustomerLogoutRequestModel request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetAuthenticatedUserId();
        var jti = User.GetTokenJti();
        var expiresAt = User.GetTokenExpiryUtc();

        if (userId <= 0 || string.IsNullOrWhiteSpace(jti))
        {
            return Unauthorized(Result<CustomerLogoutResponseModel>.UnauthorizedError("Authentication token is invalid."));
        }

        var result = await _authService.LogoutAsync(userId, jti, expiresAt, cancellationToken);
        return this.ToActionResult(result);
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> Me(
        [FromQuery] GetCurrentCustomerRequestModel request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetAuthenticatedUserId();
        if (userId <= 0)
        {
            return Unauthorized(Result<GetCurrentCustomerResponseModel>.UnauthorizedError("Authentication token is invalid."));
        }

        var result = await _authService.GetCurrentCustomerAsync(userId, cancellationToken);
        return this.ToActionResult(result);
    }

    [Authorize]
    [HttpPut("profile")]
    public async Task<IActionResult> UpdateProfile(
        [FromBody] UpdateCustomerProfileRequestModel request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetAuthenticatedUserId();
        if (userId <= 0)
        {
            return Unauthorized(Result<UpdateCustomerProfileResponseModel>.UnauthorizedError("Authentication token is invalid."));
        }

        var result = await _authService.UpdateProfileAsync(userId, request, cancellationToken);
        return this.ToActionResult(result);
    }

    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangeCustomerPasswordRequestModel request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetAuthenticatedUserId();
        if (userId <= 0)
        {
            return Unauthorized(Result<ChangeCustomerPasswordResponseModel>.UnauthorizedError("Authentication token is invalid."));
        }

        var result = await _authService.ChangePasswordAsync(userId, request, cancellationToken);
        return this.ToActionResult(result);
    }
}
