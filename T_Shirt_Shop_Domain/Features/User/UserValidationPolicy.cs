using System.Net.Mail;
using T_Shirt_Shop_Model.Features.Users;
using T_Shirt_Shop_Shared;

namespace T_Shirt_Shop_Domain.Features.User;

public sealed class UserValidationPolicy
{
    public Result<bool> ValidateCreate(CreateUserRequestModel? request)
    {
        try
        {
            if (request is null)
            {
                return Result<bool>.ValidationError("User details were not provided.");
            }

            if (string.IsNullOrWhiteSpace(request.FullName))
            {
                return Result<bool>.ValidationError("Full name is required.");
            }

            if (!IsValidEmail(request.Email))
            {
                return Result<bool>.ValidationError("Enter a valid email address.");
            }

            if (string.IsNullOrWhiteSpace(request.Password))
            {
                return Result<bool>.ValidationError("Password is required.");
            }

            if (!IsValidPhone(request.Phone))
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

    public Result<bool> ValidateUpdate(UpdateUserRequestModel? request)
    {
        try
        {
            if (request is null || request.UserId <= 0)
            {
                return Result<bool>.ValidationError("User ID must be a positive number.");
            }

            if (string.IsNullOrWhiteSpace(request.FullName))
            {
                return Result<bool>.ValidationError("Full name is required.");
            }

            if (!IsValidEmail(request.Email))
            {
                return Result<bool>.ValidationError("Enter a valid email address.");
            }

            if (!IsValidPhone(request.Phone))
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

