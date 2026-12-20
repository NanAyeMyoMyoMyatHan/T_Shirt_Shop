using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Customer_Api.Services;
using Customer_Domain.Features.Customer.Auth;
using T_Shirt_Shop_Shared;

namespace Customer_Api.Authentication;

public sealed class BearerJwtAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "Bearer";

    private readonly ICustomerAuthService _authService;
    private readonly JwtOptions _jwtOptions;
    private readonly JwtSecurityTokenHandler _tokenHandler = new();

    public BearerJwtAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        ICustomerAuthService authService,
        IOptions<JwtOptions> jwtOptions)
        : base(options, logger, encoder)
    {
        _authService = authService;
        _jwtOptions = jwtOptions.Value;
        _tokenHandler.MapInboundClaims = false;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("Authorization", out var headerValues))
        {
            return AuthenticateResult.NoResult();
        }

        var authorizationHeader = headerValues.ToString();
        if (!authorizationHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return AuthenticateResult.NoResult();
        }

        var token = authorizationHeader["Bearer ".Length..].Trim();
        if (string.IsNullOrWhiteSpace(token))
        {
            return AuthenticateResult.Fail("Bearer token is missing.");
        }

        try
        {
            var validationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtOptions.SigningKey)),
                ValidateIssuer = true,
                ValidIssuer = _jwtOptions.Issuer,
                ValidateAudience = true,
                ValidAudience = _jwtOptions.Audience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(30),
                NameClaimType = ClaimTypes.Name,
                RoleClaimType = ClaimTypes.Role
            };

            var principal = _tokenHandler.ValidateToken(token, validationParameters, out _);

            var jti = principal.FindFirstValue(JwtRegisteredClaimNames.Jti);
            var userIdClaim = principal.FindFirstValue(ClaimTypes.NameIdentifier)
                              ?? principal.FindFirstValue("user_id")
                              ?? principal.FindFirstValue(JwtRegisteredClaimNames.Sub);

            if (string.IsNullOrWhiteSpace(jti) || !int.TryParse(userIdClaim, out var userId) || userId <= 0)
            {
                return AuthenticateResult.Fail("Token claims are invalid.");
            }

            if (await _authService.IsTokenRevokedAsync(jti, Context.RequestAborted))
            {
                return AuthenticateResult.Fail("Token has been revoked.");
            }

            var ticket = new AuthenticationTicket(principal, Scheme.Name);
            return AuthenticateResult.Success(ticket);
        }
        catch (SecurityTokenExpiredException)
        {
            return AuthenticateResult.Fail("Token has expired.");
        }
        catch (SecurityTokenException)
        {
            return AuthenticateResult.Fail("Token validation failed.");
        }
        catch (Exception exception)
        {
            Logger.LogError(
                exception,
                "[Customer_Api] HandleAuthenticateAsync => Unexpected JWT validation error.");
            return AuthenticateResult.Fail("Authentication failed.");
        }
    }

    protected override async Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.ContentType = "application/json";
        var payload = Result<object>.UnauthorizedError("Please sign in to continue.");
        await Response.WriteAsync(JsonSerializer.Serialize(payload));
    }

    protected override async Task HandleForbiddenAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        Response.ContentType = "application/json";
        var payload = Result<object>.UnauthorizedError("You do not have permission to access this resource.");
        await Response.WriteAsync(JsonSerializer.Serialize(payload));
    }
}
