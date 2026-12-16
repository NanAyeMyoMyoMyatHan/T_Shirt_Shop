using System.Text.RegularExpressions;
using T_Shirt_Shop_Model.Features.Auth;
using T_Shirt_Shop_Shared;

namespace T_Shirt_Shop_Domain.Features.Admin.Auth;

public sealed partial class AuthValidationPolicy
{
    [GeneratedRegex(@"^[A-Za-z0-9._@-]+$")]
    private static partial Regex AllowedUsernamePattern();

    public Result<bool> ValidateLogin(LoginRequestModel? request)
    {
        try
        {
            if (request is null)
            {
                return Result<bool>.ValidationError("Login details were not provided.");
            }

            var username = request.Username?.Trim();
            if (string.IsNullOrWhiteSpace(username))
            {
                return Result<bool>.ValidationError("Username is required.");
            }

            if (!AllowedUsernamePattern().IsMatch(username))
            {
                return Result<bool>.ValidationError(
                    "Username must contain only English letters, numbers, or . _ @ - without spaces.");
            }

            if (string.IsNullOrWhiteSpace(request.Password))
            {
                return Result<bool>.ValidationError("Password is required.");
            }

            return Result<bool>.Success(true);
        }
        catch
        {
            return Result<bool>.SystemError("Could not validate login details.");
        }
    }

    public Result<bool> ValidateUserId(int userId)
    {
        return userId > 0
            ? Result<bool>.Success(true)
            : Result<bool>.ValidationError("Authenticated user identity is invalid.");
    }
}
