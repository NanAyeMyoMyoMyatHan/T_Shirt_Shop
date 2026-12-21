using Microsoft.AspNetCore.Http;

namespace Customer_Model.Features.Auth;

public sealed class CustomerLoginRequestModel
{
    public string UsernameOrEmail { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;
}

public sealed class CustomerLoginResponseModel
{
    public string AccessToken { get; set; } = string.Empty;

    public string TokenType { get; set; } = "Bearer";

    public DateTime ExpiresAt { get; set; }

    public CustomerUserInfoModel Customer { get; set; } = new();
}

public sealed class CustomerRegisterRequestModel
{
    public string FullName { get; set; } = string.Empty;

    public string Username { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string? Phone { get; set; }

    public string Password { get; set; } = string.Empty;

    public string ConfirmPassword { get; set; } = string.Empty;
}

public sealed class CustomerRegisterResponseModel
{
    public string AccessToken { get; set; } = string.Empty;

    public string TokenType { get; set; } = "Bearer";

    public DateTime ExpiresAt { get; set; }

    public CustomerUserInfoModel Customer { get; set; } = new();
}

public sealed class CustomerUserInfoModel
{
    public int UserId { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string Username { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string? Phone { get; set; }

    public string? ProfileImageUrl { get; set; }

    public string Role { get; set; } = string.Empty;

    public bool IsActive { get; set; }
}

public sealed class CustomerLogoutRequestModel
{
}

public sealed class CustomerLogoutResponseModel
{
    public bool IsLoggedOut { get; set; }

    public DateTime RevokedAt { get; set; }
}

public sealed class GetCurrentCustomerRequestModel
{
}

public sealed class GetCurrentCustomerResponseModel
{
    public CustomerUserInfoModel Customer { get; set; } = new();
}

public sealed class UpdateCustomerProfileRequestModel
{
    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string? Phone { get; set; }
}

public sealed class UpdateCustomerProfileResponseModel
{
    public CustomerUserInfoModel Customer { get; set; } = new();
}

public sealed class ChangeCustomerPasswordRequestModel
{
    public string CurrentPassword { get; set; } = string.Empty;

    public string NewPassword { get; set; } = string.Empty;

    public string ConfirmNewPassword { get; set; } = string.Empty;
}

public sealed class ChangeCustomerPasswordResponseModel
{
    public bool IsChanged { get; set; }
}

public sealed class UploadCustomerProfilePhotoRequestModel
{
    public IFormFile? Photo { get; set; }
}

public sealed class UploadCustomerProfilePhotoResponseModel
{
    public CustomerUserInfoModel Customer { get; set; } = new();
}

public sealed class GeneratedCustomerJwtToken
{
    public string AccessToken { get; set; } = string.Empty;

    public string TokenType { get; set; } = "Bearer";

    public DateTime ExpiresAt { get; set; }

    public string Jti { get; set; } = string.Empty;
}
