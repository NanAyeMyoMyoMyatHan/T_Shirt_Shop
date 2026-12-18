using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using T_Shirt_Shop_Database.AppDbContextModels;
using Admin_Domain.Features.Admin.User;
using Admin_Model.Features.Auth;
using T_Shirt_Shop_Shared;

namespace Admin_Domain.Features.Admin.Auth;

public sealed class AuthService : IAuthService
{
    private readonly AppDbContext _database;
    private readonly AuthValidationPolicy _validationPolicy;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        AppDbContext database,
        AuthValidationPolicy validationPolicy,
        IJwtTokenGenerator jwtTokenGenerator,
        ILogger<AuthService> logger)
    {
        _database = database;
        _validationPolicy = validationPolicy;
        _jwtTokenGenerator = jwtTokenGenerator;
        _logger = logger;
    }

    public async Task<Result<LoginResponseModel>> LoginAsync(
        LoginRequestModel request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var identifier = request?.Username?.Trim() ?? string.Empty;

            _logger.LogInformation(
                "[Admin_Domain] LoginAsync => Admin login process started. Username={Username}",
                identifier);

            var validation = _validationPolicy.ValidateLogin(request);
            if (!validation.IsSuccess)
            {
                _logger.LogWarning(
                    "[Admin_Domain] LoginAsync => Login validation failed. Username={Username}",
                    identifier);
                return Result<LoginResponseModel>.ValidationError(validation.Message);
            }

            var authRecord = await GetUserWithRoleAsync(identifier, cancellationToken);
            if (authRecord is null)
            {
                _logger.LogWarning(
                    "[Admin_Domain] LoginAsync => Account not found for login attempt. Username={Username}",
                    identifier);
                return Result<LoginResponseModel>.InvalidCredentialsError("Invalid username or password.");
            }

            var verificationUser = new TblUser
            {
                UserId = authRecord.UserId,
                FullName = authRecord.FullName,
                Username = authRecord.Username,
                Email = authRecord.Email,
                PasswordHash = authRecord.PasswordHash,
                Role = authRecord.Role
            };

            var passwordVerification = UserPasswordHasher.VerifyPassword(verificationUser, request!.Password);
            if (passwordVerification == PasswordVerificationResult.Failed)
            {
                _logger.LogWarning(
                    "[Admin_Domain] LoginAsync => Invalid password attempt. UserId={UserId}",
                    authRecord.UserId);
                return Result<LoginResponseModel>.InvalidCredentialsError("Invalid username or password.");
            }

            if (!authRecord.IsActive || authRecord.IsDeleted)
            {
                _logger.LogWarning(
                    "[Admin_Domain] LoginAsync => Disabled user attempted login. UserId={UserId}",
                    authRecord.UserId);
                return Result<LoginResponseModel>.LockedError("This account is disabled. Please contact an administrator.");
            }

            if (!authRecord.RoleIsActive || authRecord.RoleIsDeleted || !authRecord.IsAdminAccess)
            {
                _logger.LogWarning(
                    "[Admin_Domain] LoginAsync => Role lacks active admin access. UserId={UserId}, Role={Role}",
                    authRecord.UserId,
                    authRecord.Role);
                return Result<LoginResponseModel>.UnauthorizedError("This account does not have permission to access the admin portal.");
            }

            if (passwordVerification == PasswordVerificationResult.SuccessRehashNeeded)
            {
                var trackedUser = await _database.TblUsers
                    .FirstOrDefaultAsync(item => item.UserId == authRecord.UserId && !item.IsDeleted, cancellationToken);
                if (trackedUser is not null)
                {
                    trackedUser.PasswordHash = UserPasswordHasher.HashPassword(trackedUser, request.Password);
                    trackedUser.UpdatedAt = DateTime.UtcNow;
                    await _database.SaveChangesAsync(cancellationToken);
                }
            }

            var permissions = await LoadPermissionsAsync(authRecord.UserId, cancellationToken);
            var userInfo = MapUserInfo(authRecord);
            var roleInfo = MapRoleInfo(authRecord);
            var tokenResult = _jwtTokenGenerator.GenerateToken(userInfo, permissions);

            _logger.LogInformation(
                "[Admin_Domain] LoginAsync => Admin login completed successfully. UserId={UserId}, Role={Role}",
                authRecord.UserId,
                authRecord.Role);

            var response = new LoginResponseModel
            {
                AccessToken = tokenResult.AccessToken,
                TokenType = tokenResult.TokenType,
                ExpiresAt = tokenResult.ExpiresAt,
                User = userInfo,
                Role = roleInfo,
                Permissions = permissions
            };

            return Result<LoginResponseModel>.Success(response, "Login successful.");
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "[Admin_Domain] LoginAsync => Admin login failed unexpectedly.");
            return Result<LoginResponseModel>.SystemError("Unable to complete login right now. Please try again.");
        }
    }

    public async Task<Result<LogoutResponseModel>> LogoutAsync(
        int userId,
        string jti,
        DateTime expiresAt,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var idValidation = _validationPolicy.ValidateUserId(userId);
            if (!idValidation.IsSuccess || string.IsNullOrWhiteSpace(jti))
            {
                return Result<LogoutResponseModel>.UnauthorizedError("Authentication token is invalid.");
            }

            _logger.LogInformation(
                "[Admin_Domain] LogoutAsync => Revoking admin token. UserId={UserId}",
                userId);

            var alreadyRevoked = await _database.TblRevokedTokens
                .AsNoTracking()
                .AnyAsync(token => token.Jti == jti, cancellationToken);

            var revokedAt = DateTime.UtcNow;
            if (!alreadyRevoked)
            {
                _database.TblRevokedTokens.Add(new TblRevokedToken
                {
                    Jti = jti,
                    UserId = userId,
                    ExpiresAt = expiresAt,
                    RevokedAt = revokedAt
                });

                await _database.SaveChangesAsync(cancellationToken);
            }

            _logger.LogInformation(
                "[Admin_Domain] LogoutAsync => Admin logout completed successfully. UserId={UserId}",
                userId);

            return Result<LogoutResponseModel>.Success(
                new LogoutResponseModel
                {
                    IsLoggedOut = true,
                    RevokedAt = revokedAt
                },
                "Logged out successfully.");
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "[Admin_Domain] LogoutAsync => Failed to revoke token. UserId={UserId}",
                userId);
            return Result<LogoutResponseModel>.SystemError("Unable to complete logout right now. Please try again.");
        }
    }

    public async Task<Result<GetCurrentAdminResponseModel>> GetCurrentAdminAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var idValidation = _validationPolicy.ValidateUserId(userId);
            if (!idValidation.IsSuccess)
            {
                return Result<GetCurrentAdminResponseModel>.UnauthorizedError(idValidation.Message);
            }

            var user = await _database.TblUsers
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.UserId == userId && !item.IsDeleted, cancellationToken);

            if (user is null || !user.IsActive)
            {
                return Result<GetCurrentAdminResponseModel>.UnauthorizedError("Admin account is unavailable or disabled.");
            }

            var role = await _database.TblRoles
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.RoleName == user.Role && !item.IsDeleted, cancellationToken);

            if (role is null || !role.IsActive || !role.IsAdminAccess)
            {
                return Result<GetCurrentAdminResponseModel>.UnauthorizedError("Assigned role does not have active admin access.");
            }

            var permissions = await LoadPermissionsAsync(user.UserId, cancellationToken);

            var response = new GetCurrentAdminResponseModel
            {
                User = new AdminUserInfoModel
                {
                    UserId = user.UserId,
                    FullName = user.FullName,
                    Username = user.Username ?? user.Email,
                    Email = user.Email,
                    Phone = user.Phone,
                    ProfileImageUrl = user.ProfileImageUrl,
                    Role = user.Role,
                    IsActive = user.IsActive
                },
                Role = new AdminRoleInfoModel
                {
                    RoleId = role.RoleId,
                    RoleName = role.RoleName,
                    Description = role.Description,
                    IsAdminAccess = role.IsAdminAccess
                },
                Permissions = permissions
            };

            return Result<GetCurrentAdminResponseModel>.Success(response);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "[Admin_Domain] GetCurrentAdminAsync => Failed to load current admin. UserId={UserId}",
                userId);
            return Result<GetCurrentAdminResponseModel>.SystemError("Could not retrieve admin profile.");
        }
    }

    public async Task<Result<UpdateCurrentAdminProfileResponseModel>> UpdateCurrentAdminProfileAsync(
        int userId,
        UpdateCurrentAdminProfileRequestModel request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var idValidation = _validationPolicy.ValidateUserId(userId);
            if (!idValidation.IsSuccess)
            {
                return Result<UpdateCurrentAdminProfileResponseModel>.UnauthorizedError(idValidation.Message);
            }

            var validation = _validationPolicy.ValidateUpdateProfile(request);
            if (!validation.IsSuccess)
            {
                return Result<UpdateCurrentAdminProfileResponseModel>.ValidationError(validation.Message);
            }

            _logger.LogInformation(
                "[Admin_Domain] UpdateCurrentAdminProfileAsync => Admin profile update started. UserId={UserId}",
                userId);

            var user = await LoadActiveAdminUserForUpdateAsync(userId, cancellationToken);
            if (user is null)
            {
                return Result<UpdateCurrentAdminProfileResponseModel>.UnauthorizedError(
                    "Your account is unavailable or does not have active admin access.");
            }

            var fullName = request.FullName.Trim();
            var username = request.Username.Trim();
            var email = request.Email.Trim();
            var phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();

            var emailExists = await _database.TblUsers.AnyAsync(
                item => item.UserId != userId && !item.IsDeleted && item.Email == email,
                cancellationToken);
            if (emailExists)
            {
                return Result<UpdateCurrentAdminProfileResponseModel>.ConflictValidationError(
                    "This email is already used by another account.");
            }

            var usernameExists = await _database.TblUsers.AnyAsync(
                item => item.UserId != userId && !item.IsDeleted && item.Username == username,
                cancellationToken);
            if (usernameExists)
            {
                return Result<UpdateCurrentAdminProfileResponseModel>.ConflictValidationError(
                    "This username is already taken.");
            }

            user.FullName = fullName;
            user.Username = username;
            user.Email = email;
            user.Phone = phone;
            user.UpdatedAt = DateTime.UtcNow;
            await _database.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "[Admin_Domain] UpdateCurrentAdminProfileAsync => Admin profile updated successfully. UserId={UserId}",
                userId);

            var response = new UpdateCurrentAdminProfileResponseModel
            {
                User = MapUserInfo(user)
            };

            return Result<UpdateCurrentAdminProfileResponseModel>.Success(response, "Profile updated successfully.");
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "[Admin_Domain] UpdateCurrentAdminProfileAsync => Failed to update admin profile. UserId={UserId}",
                userId);
            return Result<UpdateCurrentAdminProfileResponseModel>.SystemError(
                "Could not update your profile. Please try again.");
        }
    }

    public async Task<Result<ChangeCurrentAdminPasswordResponseModel>> ChangeCurrentAdminPasswordAsync(
        int userId,
        ChangeCurrentAdminPasswordRequestModel request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var idValidation = _validationPolicy.ValidateUserId(userId);
            if (!idValidation.IsSuccess)
            {
                return Result<ChangeCurrentAdminPasswordResponseModel>.UnauthorizedError(idValidation.Message);
            }

            var validation = _validationPolicy.ValidateChangePassword(request);
            if (!validation.IsSuccess)
            {
                return Result<ChangeCurrentAdminPasswordResponseModel>.ValidationError(validation.Message);
            }

            _logger.LogInformation(
                "[Admin_Domain] ChangeCurrentAdminPasswordAsync => Password change started. UserId={UserId}",
                userId);

            var user = await LoadActiveAdminUserForUpdateAsync(userId, cancellationToken);
            if (user is null)
            {
                return Result<ChangeCurrentAdminPasswordResponseModel>.UnauthorizedError(
                    "Your account is unavailable or does not have active admin access.");
            }

            var passwordVerification = UserPasswordHasher.VerifyPassword(user, request.CurrentPassword);
            if (passwordVerification == PasswordVerificationResult.Failed)
            {
                _logger.LogWarning(
                    "[Admin_Domain] ChangeCurrentAdminPasswordAsync => Current password is incorrect. UserId={UserId}",
                    userId);
                return Result<ChangeCurrentAdminPasswordResponseModel>.ValidationError(
                    "Current password is incorrect.");
            }

            user.PasswordHash = UserPasswordHasher.HashPassword(user, request.NewPassword);
            user.UpdatedAt = DateTime.UtcNow;
            await _database.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "[Admin_Domain] ChangeCurrentAdminPasswordAsync => Password changed successfully. UserId={UserId}",
                userId);

            return Result<ChangeCurrentAdminPasswordResponseModel>.Success(
                new ChangeCurrentAdminPasswordResponseModel { IsChanged = true },
                "Password updated successfully.");
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "[Admin_Domain] ChangeCurrentAdminPasswordAsync => Failed to change password. UserId={UserId}",
                userId);
            return Result<ChangeCurrentAdminPasswordResponseModel>.SystemError(
                "Could not update your password. Please try again.");
        }
    }

    public async Task<Result<UploadAdminProfilePhotoResponseModel>> UpdateAdminProfilePhotoAsync(
        int userId,
        string profileImageUrl,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var idValidation = _validationPolicy.ValidateUserId(userId);
            if (!idValidation.IsSuccess)
            {
                return Result<UploadAdminProfilePhotoResponseModel>.UnauthorizedError(idValidation.Message);
            }

            if (string.IsNullOrWhiteSpace(profileImageUrl))
            {
                return Result<UploadAdminProfilePhotoResponseModel>.ValidationError(
                    "Profile photo could not be saved.");
            }

            _logger.LogInformation(
                "[Admin_Domain] UpdateAdminProfilePhotoAsync => Profile photo update started. UserId={UserId}",
                userId);

            var user = await LoadActiveAdminUserForUpdateAsync(userId, cancellationToken);
            if (user is null)
            {
                return Result<UploadAdminProfilePhotoResponseModel>.UnauthorizedError(
                    "Your account is unavailable or does not have active admin access.");
            }

            user.ProfileImageUrl = profileImageUrl.Trim();
            user.UpdatedAt = DateTime.UtcNow;
            await _database.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "[Admin_Domain] UpdateAdminProfilePhotoAsync => Profile photo updated successfully. UserId={UserId}",
                userId);

            return Result<UploadAdminProfilePhotoResponseModel>.Success(
                new UploadAdminProfilePhotoResponseModel { ProfileImageUrl = user.ProfileImageUrl },
                "Profile photo updated successfully.");
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "[Admin_Domain] UpdateAdminProfilePhotoAsync => Failed to update profile photo. UserId={UserId}",
                userId);
            return Result<UploadAdminProfilePhotoResponseModel>.SystemError(
                "Could not update your profile photo. Please try again.");
        }
    }

    public async Task<Result<GetCurrentPermissionsResponseModel>> GetCurrentPermissionsAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var idValidation = _validationPolicy.ValidateUserId(userId);
            if (!idValidation.IsSuccess)
            {
                return Result<GetCurrentPermissionsResponseModel>.UnauthorizedError(idValidation.Message);
            }

            var user = await _database.TblUsers
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.UserId == userId && !item.IsDeleted && item.IsActive, cancellationToken);

            if (user is null)
            {
                return Result<GetCurrentPermissionsResponseModel>.UnauthorizedError("Admin account is unavailable or disabled.");
            }

            var permissions = await LoadPermissionsAsync(userId, cancellationToken);

            var response = new GetCurrentPermissionsResponseModel
            {
                UserId = user.UserId,
                RoleName = user.Role,
                Permissions = permissions,
                RetrievedAt = DateTime.UtcNow
            };

            return Result<GetCurrentPermissionsResponseModel>.Success(response);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "[Admin_Domain] GetCurrentPermissionsAsync => Failed to load permissions. UserId={UserId}",
                userId);
            return Result<GetCurrentPermissionsResponseModel>.SystemError("Could not retrieve permissions.");
        }
    }

    public async Task<bool> HasPermissionAsync(
        int userId,
        string permissionCode,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (userId <= 0 || string.IsNullOrWhiteSpace(permissionCode))
            {
                return false;
            }

            var permissions = await LoadPermissionsAsync(userId, cancellationToken);
            return permissions.Contains(permissionCode.Trim(), StringComparer.OrdinalIgnoreCase);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "[Admin_Domain] HasPermissionAsync => Failed checking permission. UserId={UserId}, Permission={Permission}",
                userId,
                permissionCode);
            return false;
        }
    }

    public async Task<bool> IsTokenRevokedAsync(
        string jti,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(jti))
            {
                return true;
            }

            return await _database.TblRevokedTokens
                .AsNoTracking()
                .AnyAsync(token => token.Jti == jti, cancellationToken);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "[Admin_Domain] IsTokenRevokedAsync => Failed checking token revocation.");
            return true;
        }
    }

    private async Task<AdminAuthRecord?> GetUserWithRoleAsync(
        string identifier,
        CancellationToken cancellationToken)
    {
        var records = await _database.Database
            .SqlQuery<AdminAuthRecord>($"EXEC dbo.sp_GetUserWithRoleForAuth @Identifier = {identifier}")
            .ToListAsync(cancellationToken);

        return records.FirstOrDefault();
    }

    private async Task<IReadOnlyList<string>> LoadPermissionsAsync(
        int userId,
        CancellationToken cancellationToken)
    {
        var permissions = await _database.Database
            .SqlQuery<string>($"EXEC dbo.sp_GetUserPermissionsByUserId @UserId = {userId}")
            .ToListAsync(cancellationToken);

        return permissions;
    }

    private async Task<TblUser?> LoadActiveAdminUserForUpdateAsync(
        int userId,
        CancellationToken cancellationToken)
    {
        var user = await _database.TblUsers
            .FirstOrDefaultAsync(item => item.UserId == userId && !item.IsDeleted, cancellationToken);

        if (user is null || !user.IsActive)
        {
            return null;
        }

        var hasActiveAdminRole = await _database.TblRoles
            .AsNoTracking()
            .AnyAsync(
                role => role.RoleName == user.Role
                        && !role.IsDeleted
                        && role.IsActive
                        && role.IsAdminAccess,
                cancellationToken);

        return hasActiveAdminRole ? user : null;
    }

    private static AdminUserInfoModel MapUserInfo(TblUser user)
    {
        return new AdminUserInfoModel
        {
            UserId = user.UserId,
            FullName = user.FullName,
            Username = user.Username ?? user.Email,
            Email = user.Email,
            Phone = user.Phone,
            ProfileImageUrl = user.ProfileImageUrl,
            Role = user.Role,
            IsActive = user.IsActive
        };
    }

    private static AdminUserInfoModel MapUserInfo(AdminAuthRecord record)
    {
        return new AdminUserInfoModel
        {
            UserId = record.UserId,
            FullName = record.FullName,
            Username = record.Username ?? record.Email,
            Email = record.Email,
            Phone = record.Phone,
            ProfileImageUrl = record.ProfileImageUrl,
            Role = record.Role,
            IsActive = record.IsActive
        };
    }

    private static AdminRoleInfoModel MapRoleInfo(AdminAuthRecord record)
    {
        return new AdminRoleInfoModel
        {
            RoleId = record.RoleId,
            RoleName = record.Role,
            IsAdminAccess = record.IsAdminAccess
        };
    }

    private sealed class AdminAuthRecord
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? Username { get; set; }
        public string Email { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string? ProfileImageUrl { get; set; }
        public string Role { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public bool IsDeleted { get; set; }
        public int RoleId { get; set; }
        public bool IsAdminAccess { get; set; }
        public bool RoleIsActive { get; set; }
        public bool RoleIsDeleted { get; set; }
    }
}
