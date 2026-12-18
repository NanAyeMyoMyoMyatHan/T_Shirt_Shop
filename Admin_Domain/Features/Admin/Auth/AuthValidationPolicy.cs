using System.Net.Mail;
using System.Text.RegularExpressions;
using Admin_Model.Features.Auth;
using T_Shirt_Shop_Shared;

namespace Admin_Domain.Features.Admin.Auth;

public sealed partial class AuthValidationPolicy
{
    [GeneratedRegex(@"^[A-Za-z0-9._@-]+$")]
    private static partial Regex AllowedUsernamePattern();

    [GeneratedRegex(@"^[A-Za-z\s.'-]+$")]
    private static partial Regex AllowedFullNamePattern();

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

    public Result<bool> ValidateUpdateProfile(UpdateCurrentAdminProfileRequestModel? request)
    {
        try
        {
            if (request is null)
            {
                return Result<bool>.ValidationError("Profile details were not provided.");
            }

            var fullName = request.FullName?.Trim();
            if (string.IsNullOrWhiteSpace(fullName) || !AllowedFullNamePattern().IsMatch(fullName))
            {
                return Result<bool>.ValidationError("Full name is required and must contain English letters only.");
            }

            var username = request.Username?.Trim();
            if (string.IsNullOrWhiteSpace(username) || !AllowedUsernamePattern().IsMatch(username))
            {
                return Result<bool>.ValidationError(
                    "Username is required and must contain only English letters, numbers, or . _ @ - without spaces.");
            }

            if (!IsValidEmail(request.Email?.Trim()))
            {
                return Result<bool>.ValidationError("Enter a valid email address.");
            }

            var phone = request.Phone?.Trim();
            if (!string.IsNullOrWhiteSpace(phone) && !phone.All(char.IsDigit))
            {
                return Result<bool>.ValidationError("Phone number must contain digits only.");
            }

            return Result<bool>.Success(true);
        }
        catch
        {
            return Result<bool>.SystemError("Could not validate the profile details.");
        }
    }

    public Result<bool> ValidateChangePassword(ChangeCurrentAdminPasswordRequestModel? request)
    {
        try
        {
            if (request is null)
            {
                return Result<bool>.ValidationError("Password details were not provided.");
            }

            if (string.IsNullOrWhiteSpace(request.CurrentPassword))
            {
                return Result<bool>.ValidationError("Current password is required.");
            }

            if (string.IsNullOrWhiteSpace(request.NewPassword))
            {
                return Result<bool>.ValidationError("New password is required.");
            }

            if (!string.Equals(request.NewPassword, request.ConfirmNewPassword, StringComparison.Ordinal))
            {
                return Result<bool>.ValidationError("New password and confirmation password do not match.");
            }

            return Result<bool>.Success(true);
        }
        catch
        {
            return Result<bool>.SystemError("Could not validate the password details.");
        }
    }

    private static bool IsValidEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return false;
        }

        try
        {
            var address = new MailAddress(email);
            return string.Equals(address.Address, email, StringComparison.OrdinalIgnoreCase);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
