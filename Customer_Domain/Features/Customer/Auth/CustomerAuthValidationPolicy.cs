using System.Net.Mail;
using System.Text.RegularExpressions;
using Customer_Model.Features.Auth;
using T_Shirt_Shop_Shared;

namespace Customer_Domain.Features.Customer.Auth;

public sealed partial class CustomerAuthValidationPolicy
{
    [GeneratedRegex(@"^[A-Za-z0-9._@-]+$")]
    private static partial Regex AllowedUsernamePattern();

    [GeneratedRegex(@"^[A-Za-z\s.'-]+$")]
    private static partial Regex AllowedFullNamePattern();

    [GeneratedRegex(@"^[0-9]+$")]
    private static partial Regex DigitsOnlyPattern();

    [GeneratedRegex(@"^[\x21-\x7E]+$")]
    private static partial Regex AsciiPasswordPattern();

    public Result<bool> ValidateLogin(CustomerLoginRequestModel? request)
    {
        try
        {
            if (request is null)
            {
                return Result<bool>.ValidationError("Please enter your login details.");
            }

            var identifier = request.UsernameOrEmail?.Trim();
            if (string.IsNullOrWhiteSpace(identifier))
            {
                return Result<bool>.ValidationError("Email or phone number is required.");
            }

            if (!AllowedUsernamePattern().IsMatch(identifier))
            {
                return Result<bool>.ValidationError(
                    "Email or phone number must contain only English letters, numbers, or . _ @ - without spaces.");
            }

            if (string.IsNullOrWhiteSpace(request.Password))
            {
                return Result<bool>.ValidationError("Password is required.");
            }

            if (!AsciiPasswordPattern().IsMatch(request.Password))
            {
                return Result<bool>.ValidationError(
                    "Password must contain only English letters, numbers, and symbols without spaces.");
            }

            return Result<bool>.Success(true);
        }
        catch
        {
            return Result<bool>.SystemError("Could not validate login details.");
        }
    }

    public Result<bool> ValidateRegister(CustomerRegisterRequestModel? request)
    {
        try
        {
            if (request is null)
            {
                return Result<bool>.ValidationError("Please enter your registration details.");
            }

            var fullName = request.FullName?.Trim();
            if (string.IsNullOrWhiteSpace(fullName) || !AllowedFullNamePattern().IsMatch(fullName))
            {
                return Result<bool>.ValidationError("Full name is required and must contain English letters only.");
            }

            var username = request.Username?.Trim();
            if (!string.IsNullOrWhiteSpace(username) && !AllowedUsernamePattern().IsMatch(username))
            {
                return Result<bool>.ValidationError(
                    "Username must contain only English letters, numbers, or . _ @ - without spaces.");
            }

            var email = request.Email?.Trim();
            if (!IsValidEmail(email))
            {
                return Result<bool>.ValidationError("Please enter a valid email address.");
            }

            var phone = request.Phone?.Trim();
            if (!string.IsNullOrWhiteSpace(phone) && !DigitsOnlyPattern().IsMatch(phone))
            {
                return Result<bool>.ValidationError("Phone number must contain digits (0-9) only.");
            }

            if (string.IsNullOrWhiteSpace(request.Password))
            {
                return Result<bool>.ValidationError("Password is required.");
            }

            if (!AsciiPasswordPattern().IsMatch(request.Password))
            {
                return Result<bool>.ValidationError(
                    "Password must contain only English letters, numbers, and symbols without spaces.");
            }

            if (!string.Equals(request.Password, request.ConfirmPassword, StringComparison.Ordinal))
            {
                return Result<bool>.ValidationError("Password and confirmation password do not match.");
            }

            return Result<bool>.Success(true);
        }
        catch
        {
            return Result<bool>.SystemError("Could not validate registration details.");
        }
    }

    public Result<bool> ValidateUpdateProfile(UpdateCustomerProfileRequestModel? request)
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

            if (!IsValidEmail(request.Email?.Trim()))
            {
                return Result<bool>.ValidationError("Please enter a valid email address.");
            }

            var phone = request.Phone?.Trim();
            if (!string.IsNullOrWhiteSpace(phone) && !DigitsOnlyPattern().IsMatch(phone))
            {
                return Result<bool>.ValidationError("Phone number must contain digits (0-9) only.");
            }

            return Result<bool>.Success(true);
        }
        catch
        {
            return Result<bool>.SystemError("Could not validate profile details.");
        }
    }

    public Result<bool> ValidateChangePassword(ChangeCustomerPasswordRequestModel? request)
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

            if (string.IsNullOrWhiteSpace(request.NewPassword) || !AsciiPasswordPattern().IsMatch(request.NewPassword))
            {
                return Result<bool>.ValidationError(
                    "New password is required and must contain only English letters, numbers, and symbols without spaces.");
            }

            if (!string.Equals(request.NewPassword, request.ConfirmNewPassword, StringComparison.Ordinal))
            {
                return Result<bool>.ValidationError("New password and confirmation password do not match.");
            }

            return Result<bool>.Success(true);
        }
        catch
        {
            return Result<bool>.SystemError("Could not validate password details.");
        }
    }

    public Result<bool> ValidateUserId(int userId)
    {
        return userId > 0
            ? Result<bool>.Success(true)
            : Result<bool>.ValidationError("Authenticated customer identity is invalid.");
    }

    private static bool IsValidEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email) || !AllowedUsernamePattern().IsMatch(email))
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
