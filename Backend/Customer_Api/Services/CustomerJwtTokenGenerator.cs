using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Customer_Domain.Features.Customer.Auth;
using Customer_Model.Features.Auth;

namespace Customer_Api.Services;

public sealed class CustomerJwtTokenGenerator : ICustomerJwtTokenGenerator
{
    private readonly JwtOptions _options;

    public CustomerJwtTokenGenerator(IOptions<JwtOptions> options)
    {
        _options = options.Value;
    }

    public GeneratedCustomerJwtToken GenerateToken(CustomerUserInfoModel customer)
    {
        var jti = Guid.NewGuid().ToString("N");
        var now = DateTime.UtcNow;
        var expiresAt = now.AddMinutes(_options.ExpirationMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, customer.UserId.ToString()),
            new(ClaimTypes.NameIdentifier, customer.UserId.ToString()),
            new("user_id", customer.UserId.ToString()),
            new(ClaimTypes.Name, customer.Username),
            new("username", customer.Username),
            new(ClaimTypes.Email, customer.Email),
            new(ClaimTypes.Role, customer.Role),
            new("role", customer.Role),
            new(JwtRegisteredClaimNames.Jti, jti),
            new(JwtRegisteredClaimNames.Iat, EpochTime.GetIntDate(now).ToString(), ClaimValueTypes.Integer64)
        };

        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey));
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            NotBefore = now,
            Expires = expiresAt,
            SigningCredentials = credentials
        };

        var handler = new JwtSecurityTokenHandler();
        var token = handler.CreateToken(descriptor);
        var encodedToken = handler.WriteToken(token);

        return new GeneratedCustomerJwtToken
        {
            AccessToken = encodedToken,
            TokenType = "Bearer",
            ExpiresAt = expiresAt,
            Jti = jti
        };
    }
}
