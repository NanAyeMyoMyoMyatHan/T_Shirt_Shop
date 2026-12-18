using Microsoft.AspNetCore.Http;

namespace Admin_Model.Features.Auth;

public sealed class LoginRequestModel
{
    public string Username { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;
}

public sealed class LoginResponseModel
{
    public string AccessToken { get; set; } = string.Empty;

    public string TokenType { get; set; } = "Bearer";

    public DateTime ExpiresAt { get; set; }

    public AdminUserInfoModel User { get; set; } = new();

    public AdminRoleInfoModel Role { get; set; } = new();

    public IReadOnlyList<string> Permissions { get; set; } = Array.Empty<string>();
}

public sealed class AdminUserInfoModel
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

public sealed class AdminRoleInfoModel
{
    public int RoleId { get; set; }

    public string RoleName { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool IsAdminAccess { get; set; }
}

public sealed class LogoutRequestModel
{
}

public sealed class LogoutResponseModel
{
    public bool IsLoggedOut { get; set; }

    public DateTime RevokedAt { get; set; }
}

public sealed class GetCurrentAdminRequestModel
{
}

public sealed class GetCurrentAdminResponseModel
{
    public AdminUserInfoModel User { get; set; } = new();

    public AdminRoleInfoModel Role { get; set; } = new();

    public IReadOnlyList<string> Permissions { get; set; } = Array.Empty<string>();
}

public sealed class UpdateCurrentAdminProfileRequestModel
{
    public string FullName { get; set; } = string.Empty;

    public string Username { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string? Phone { get; set; }
}

public sealed class UpdateCurrentAdminProfileResponseModel
{
    public AdminUserInfoModel User { get; set; } = new();
}

public sealed class ChangeCurrentAdminPasswordRequestModel
{
    public string CurrentPassword { get; set; } = string.Empty;

    public string NewPassword { get; set; } = string.Empty;

    public string ConfirmNewPassword { get; set; } = string.Empty;
}

public sealed class ChangeCurrentAdminPasswordResponseModel
{
    public bool IsChanged { get; set; }
}

public sealed class UploadAdminProfilePhotoRequestModel
{
    public IFormFile? Photo { get; set; }
}

public sealed class UploadAdminProfilePhotoResponseModel
{
    public string ProfileImageUrl { get; set; } = string.Empty;
}

public sealed class GetCurrentPermissionsRequestModel
{
}

public sealed class GetCurrentPermissionsResponseModel
{
    public int UserId { get; set; }

    public string RoleName { get; set; } = string.Empty;

    public IReadOnlyList<string> Permissions { get; set; } = Array.Empty<string>();

    public DateTime RetrievedAt { get; set; }
}

public sealed class GetAdminDashboardRequestModel
{
}

public sealed class DashboardDailyTrendModel
{
    public DateTime Date { get; set; }

    public string Label { get; set; } = string.Empty;

    public int UserCount { get; set; }

    public int OrderCount { get; set; }
}

public sealed class GetAdminDashboardResponseModel
{
    public int TotalOrders { get; set; }

    public int TotalUsers { get; set; }

    public decimal TotalRevenue { get; set; }

    public IReadOnlyList<DashboardDailyTrendModel> DailyTrends { get; set; } = Array.Empty<DashboardDailyTrendModel>();

    public DateTime LoadedAt { get; set; }
}
