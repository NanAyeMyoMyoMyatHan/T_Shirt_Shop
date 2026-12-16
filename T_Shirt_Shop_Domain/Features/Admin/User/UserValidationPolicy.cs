using System.Net.Mail;
using System.Text.RegularExpressions;
using T_Shirt_Shop_Model.Features.Users;
using T_Shirt_Shop_Shared;

namespace T_Shirt_Shop_Domain.Features.Admin.User;

public sealed partial class UserValidationPolicy
{
    [GeneratedRegex(@"^[A-Za-z0-9._@-]+$")]
    private static partial Regex AllowedUsernamePattern();

    [GeneratedRegex(@"^[A-Za-z\s.'-]+$")]
    private static partial Regex AllowedFullNamePattern();

    public Result<bool> ValidateCreate(CreateUserRequestModel? request)
    {
        try
        {
            if (request is null)
            {
                return Result<bool>.ValidationError("User details were not provided.");
            }

            var fullName = request.FullName?.Trim();
            if (string.IsNullOrWhiteSpace(fullName) || !AllowedFullNamePattern().IsMatch(fullName))
            {
                return Result<bool>.ValidationError("Full name is required and must contain English letters only.");
            }

            if (!string.IsNullOrWhiteSpace(request.Username)
                && !AllowedUsernamePattern().IsMatch(request.Username.Trim()))
            {
                return Result<bool>.ValidationError(
                    "Username must contain only English letters, numbers, or . _ @ - without spaces.");
            }

            if (!IsValidEmail(request.Email?.Trim()))
            {
                return Result<bool>.ValidationError("Enter a valid email address.");
            }

            if (string.IsNullOrWhiteSpace(request.Password))
            {
                return Result<bool>.ValidationError("Password is required.");
            }

            if (!IsValidPhone(request.Phone?.Trim()))
            {
                return Result<bool>.ValidationError("Phone number must contain digits only.");
            }

            if (string.IsNullOrWhiteSpace(request.Role))
            {
                return Result<bool>.ValidationError("Please select a role.");
            }

            return Result<bool>.Success(true);
        }
        catch
        {
            return Result<bool>.SystemError("Could not validate the user details.");
        }
    }

    public Result<bool> ValidateUpdate(UpdateUserRequestModel? request)
    {
        try
        {
            if (request is null || request.UserId <= 0)
            {
                return Result<bool>.ValidationError("User ID must be a positive number.");
            }

            var fullName = request.FullName?.Trim();
            if (string.IsNullOrWhiteSpace(fullName) || !AllowedFullNamePattern().IsMatch(fullName))
            {
                return Result<bool>.ValidationError("Full name is required and must contain English letters only.");
            }

            if (!IsValidEmail(request.Email?.Trim()))
            {
                return Result<bool>.ValidationError("Enter a valid email address.");
            }

            if (!IsValidPhone(request.Phone?.Trim()))
            {
                return Result<bool>.ValidationError("Phone number must contain digits only.");
            }

            return Result<bool>.Success(true);
        }
        catch
        {
            return Result<bool>.SystemError("Could not validate the user details.");
        }
    }

    public Result<bool> ValidateUserId(int userId)
    {
        return userId > 0
            ? Result<bool>.Success(true)
            : Result<bool>.ValidationError("User ID must be a positive number.");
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

    private static bool IsValidPhone(string? phone)
    {
        return string.IsNullOrWhiteSpace(phone) || phone.All(char.IsDigit);
    }
}
