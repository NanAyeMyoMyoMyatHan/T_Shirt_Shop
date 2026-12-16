using T_Shirt_Shop_Model.Features.Auth;

namespace T_Shirt_Shop_Domain.Features.Admin.Auth;

public sealed class GeneratedJwtToken
{
    public string AccessToken { get; set; } = string.Empty;

    public string TokenType { get; set; } = "Bearer";

    public DateTime ExpiresAt { get; set; }

    public string Jti { get; set; } = string.Empty;
}

public interface IJwtTokenGenerator
{
    GeneratedJwtToken GenerateToken(AdminUserInfoModel user, IReadOnlyList<string> permissions);
}
