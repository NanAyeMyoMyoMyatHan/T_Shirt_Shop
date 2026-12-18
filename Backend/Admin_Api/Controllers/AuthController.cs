using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Admin_Domain.Features.Admin.Auth;
using Admin_Model.Features.Auth;
using T_Shirt_Shop_Shared;

namespace Admin_Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private const long MaxProfilePhotoBytes = 5 * 1024 * 1024;
    private const long MaxProfilePhotoRequestBytes = 6 * 1024 * 1024;
    private static readonly HashSet<string> AllowedProfilePhotoExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };
    private static readonly HashSet<string> AllowedProfilePhotoContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/jpg", "image/png", "image/webp"
    };

    private readonly IAuthService _authService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AuthController> _logger;

    public AuthController(
        IAuthService authService,
        IConfiguration configuration,
        ILogger<AuthController> logger)
    {
        _authService = authService;
        _configuration = configuration;
        _logger = logger;
    }

    [AllowAnonymous]
    [EnableRateLimiting("AuthLoginPolicy")]
    [HttpPost("login")]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequestModel request,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "[Admin_Api] Login => Login request received. Username={Username}",
            request?.Username?.Trim() ?? string.Empty);

        var result = await _authService.LoginAsync(request!, cancellationToken);
        return this.ToActionResult(result);
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(
        [FromBody] LogoutRequestModel request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetAuthenticatedUserId();
        var jti = User.GetTokenJti();
        var expiresAt = User.GetTokenExpiryUtc();

        if (userId <= 0 || string.IsNullOrWhiteSpace(jti))
        {
            return Unauthorized(Result<LogoutResponseModel>.UnauthorizedError("Authentication token is invalid."));
        }

        _logger.LogInformation(
            "[Admin_Api] Logout => Logout request received. UserId={UserId}",
            userId);

        var result = await _authService.LogoutAsync(userId, jti, expiresAt, cancellationToken);
        return this.ToActionResult(result);
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> Me(
        [FromQuery] GetCurrentAdminRequestModel request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetAuthenticatedUserId();
        if (userId <= 0)
        {
            return Unauthorized(Result<GetCurrentAdminResponseModel>.UnauthorizedError("Authentication token is invalid."));
        }

        var result = await _authService.GetCurrentAdminAsync(userId, cancellationToken);
        return this.ToActionResult(result);
    }

    [Authorize]
    [HttpGet("permissions")]
    public async Task<IActionResult> Permissions(
        [FromQuery] GetCurrentPermissionsRequestModel request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetAuthenticatedUserId();
        if (userId <= 0)
        {
            return Unauthorized(Result<GetCurrentPermissionsResponseModel>.UnauthorizedError("Authentication token is invalid."));
        }

        var result = await _authService.GetCurrentPermissionsAsync(userId, cancellationToken);
        return this.ToActionResult(result);
    }

    [Authorize]
    [HttpPut("profile")]
    public async Task<IActionResult> UpdateProfile(
        [FromBody] UpdateCurrentAdminProfileRequestModel request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetAuthenticatedUserId();
        if (userId <= 0)
        {
            return Unauthorized(Result<UpdateCurrentAdminProfileResponseModel>.UnauthorizedError("Authentication token is invalid."));
        }

        _logger.LogInformation(
            "[Admin_Api] UpdateProfile => Profile update request received. UserId={UserId}",
            userId);

        var result = await _authService.UpdateCurrentAdminProfileAsync(userId, request, cancellationToken);
        return this.ToActionResult(result);
    }

    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangeCurrentAdminPasswordRequestModel request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetAuthenticatedUserId();
        if (userId <= 0)
        {
            return Unauthorized(Result<ChangeCurrentAdminPasswordResponseModel>.UnauthorizedError("Authentication token is invalid."));
        }

        _logger.LogInformation(
            "[Admin_Api] ChangePassword => Password change request received. UserId={UserId}",
            userId);

        var result = await _authService.ChangeCurrentAdminPasswordAsync(userId, request, cancellationToken);
        return this.ToActionResult(result);
    }

    [Authorize]
    [HttpPost("profile-photo")]
    [RequestSizeLimit(MaxProfilePhotoRequestBytes)]
    public async Task<IActionResult> UploadProfilePhoto(
        [FromForm] UploadAdminProfilePhotoRequestModel request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetAuthenticatedUserId();
        if (userId <= 0)
        {
            return Unauthorized(Result<UploadAdminProfilePhotoResponseModel>.UnauthorizedError("Authentication token is invalid."));
        }

        _logger.LogInformation(
            "[Admin_Api] UploadProfilePhoto => Profile photo upload request received. UserId={UserId}",
            userId);

        var photo = request?.Photo;
        if (photo is null || photo.Length <= 0)
        {
            return BadRequest(Result<UploadAdminProfilePhotoResponseModel>.ValidationError(
                "Please choose a profile photo to upload."));
        }

        if (photo.Length > MaxProfilePhotoBytes)
        {
            return BadRequest(Result<UploadAdminProfilePhotoResponseModel>.ValidationError(
                "Profile photo size must not exceed 5 MB."));
        }

        var extension = Path.GetExtension(photo.FileName);
        if (string.IsNullOrWhiteSpace(extension)
            || !AllowedProfilePhotoExtensions.Contains(extension)
            || !AllowedProfilePhotoContentTypes.Contains(photo.ContentType ?? string.Empty))
        {
            return BadRequest(Result<UploadAdminProfilePhotoResponseModel>.ValidationError(
                "Allowed image formats: JPG, JPEG, PNG, WEBP."));
        }

        var uploadRootPath = _configuration["FileStorage:RootPath"];
        if (string.IsNullOrWhiteSpace(uploadRootPath))
        {
            uploadRootPath = @"D:\T_Shirt_Shop_Uploads";
        }

        var profilesFolder = Path.Combine(uploadRootPath, "profiles");
        Directory.CreateDirectory(profilesFolder);

        var fileName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var fullPath = Path.Combine(profilesFolder, fileName);

        await using (var stream = new FileStream(fullPath, FileMode.Create))
        {
            await photo.CopyToAsync(stream, cancellationToken);
        }

        var currentProfile = await _authService.GetCurrentAdminAsync(userId, cancellationToken);
        var previousImageUrl = currentProfile.IsSuccess ? currentProfile.Data?.User.ProfileImageUrl : null;

        var result = await _authService.UpdateAdminProfilePhotoAsync(
            userId,
            $"/uploads/profiles/{fileName}",
            cancellationToken);

        if (!result.IsSuccess)
        {
            DeleteFileIfExists(fullPath);
            return this.ToActionResult(result);
        }

        DeleteProfilePhotoFile(previousImageUrl, uploadRootPath);
        return this.ToActionResult(result);
    }

    private void DeleteProfilePhotoFile(string? profileImageUrl, string uploadRootPath)
    {
        const string profileUploadPrefix = "/uploads/profiles/";
        if (string.IsNullOrWhiteSpace(profileImageUrl)
            || !profileImageUrl.StartsWith(profileUploadPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var fileName = Path.GetFileName(profileImageUrl);
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return;
        }

        var profilesFolder = Path.GetFullPath(Path.Combine(uploadRootPath, "profiles"));
        var fullPath = Path.GetFullPath(Path.Combine(profilesFolder, fileName));
        if (!fullPath.StartsWith(profilesFolder, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        DeleteFileIfExists(fullPath);
    }

    private void DeleteFileIfExists(string fullPath)
    {
        try
        {
            if (System.IO.File.Exists(fullPath))
            {
                System.IO.File.Delete(fullPath);
            }
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                exception,
                "[Admin_Api] DeleteFileIfExists => Could not delete profile photo file.");
        }
    }
}
