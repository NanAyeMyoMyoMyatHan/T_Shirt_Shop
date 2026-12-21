using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Customer_Model.Features.Auth;
using T_Shirt_Shop_Database.AppDbContextModels;
using T_Shirt_Shop_Shared;

namespace Customer_Domain.Features.Customer.Auth;

public sealed class CustomerAuthService : ICustomerAuthService
{
    private const string CustomerRoleName = "Customer";

    private readonly AppDbContext _database;
    private readonly CustomerAuthValidationPolicy _validationPolicy;
    private readonly ICustomerJwtTokenGenerator _jwtTokenGenerator;
    private readonly ILogger<CustomerAuthService> _logger;

    public CustomerAuthService(
        AppDbContext database,
        CustomerAuthValidationPolicy validationPolicy,
        ICustomerJwtTokenGenerator jwtTokenGenerator,
        ILogger<CustomerAuthService> logger)
    {
        _database = database;
        _validationPolicy = validationPolicy;
        _jwtTokenGenerator = jwtTokenGenerator;
        _logger = logger;
    }

    public async Task<Result<CustomerLoginResponseModel>> LoginAsync(
        CustomerLoginRequestModel request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var identifier = request?.UsernameOrEmail?.Trim() ?? string.Empty;

            _logger.LogInformation(
                "[Customer_Domain] LoginAsync => Customer login process started. Identifier={Identifier}",
                identifier);

            var validation = _validationPolicy.ValidateLogin(request);
            if (!validation.IsSuccess)
            {
                return Result<CustomerLoginResponseModel>.ValidationError(validation.Message);
            }

            var normalized = identifier.ToLowerInvariant();
            var user = await _database.TblUsers
                .FirstOrDefaultAsync(
                    item => (item.Username != null && item.Username.ToLower() == normalized)
                            || item.Email.ToLower() == normalized
                            || (item.Phone != null && item.Phone == identifier),
                    cancellationToken);

            if (user is null)
            {
                return Result<CustomerLoginResponseModel>.InvalidCredentialsError(
                    "Invalid username/email or password.");
            }

            var passwordVerification = CustomerPasswordHasher.VerifyPassword(user, request!.Password);
            if (passwordVerification == PasswordVerificationResult.Failed)
            {
                return Result<CustomerLoginResponseModel>.InvalidCredentialsError(
                    "Invalid username/email or password.");
            }

            if (!user.IsActive || user.IsDeleted)
            {
                return Result<CustomerLoginResponseModel>.LockedError(
                    "Your account is currently disabled. Please contact customer support.");
            }

            var role = await _database.TblRoles
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.RoleName == user.Role, cancellationToken);

            if (role is null || !role.IsActive || role.IsDeleted || role.IsAdminAccess)
            {
                return Result<CustomerLoginResponseModel>.UnauthorizedError(
                    "This account does not have access to the customer storefront.");
            }

            if (passwordVerification == PasswordVerificationResult.SuccessRehashNeeded)
            {
                user.PasswordHash = CustomerPasswordHasher.HashPassword(user, request.Password);
                user.UpdatedAt = DateTime.UtcNow;
                await _database.SaveChangesAsync(cancellationToken);
            }

            var customerInfo = MapCustomerInfo(user);
            var tokenResult = _jwtTokenGenerator.GenerateToken(customerInfo);

            _logger.LogInformation(
                "[Customer_Domain] LoginAsync => Customer login completed successfully. UserId={UserId}",
                user.UserId);

            return Result<CustomerLoginResponseModel>.Success(
                new CustomerLoginResponseModel
                {
                    AccessToken = tokenResult.AccessToken,
                    TokenType = tokenResult.TokenType,
                    ExpiresAt = tokenResult.ExpiresAt,
                    Customer = customerInfo
                },
                "Welcome back to TeeLove!");
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "[Customer_Domain] LoginAsync => Unexpected error during customer login.");
            return Result<CustomerLoginResponseModel>.SystemError(
                "Unable to sign in right now. Please try again shortly.");
        }
    }

    public async Task<Result<CustomerRegisterResponseModel>> RegisterAsync(
        CustomerRegisterRequestModel request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var email = request?.Email?.Trim() ?? string.Empty;
            var username = string.IsNullOrWhiteSpace(request?.Username)
                ? email
                : request.Username.Trim();

            _logger.LogInformation(
                "[Customer_Domain] RegisterAsync => Customer registration started. Username={Username}",
                username);

            var validation = _validationPolicy.ValidateRegister(request);
            if (!validation.IsSuccess)
            {
                return Result<CustomerRegisterResponseModel>.ValidationError(validation.Message);
            }

            var normalizedUsername = username.ToLowerInvariant();
            var existingUsername = await _database.TblUsers
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    item => item.Username != null && item.Username.ToLower() == normalizedUsername,
                    cancellationToken);

            if (existingUsername is not null)
            {
                return Result<CustomerRegisterResponseModel>.ConflictValidationError(
                    "This username is already taken. Please choose another one.");
            }

            var normalizedEmail = email.ToLowerInvariant();
            var existingEmail = await _database.TblUsers
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    item => item.Email.ToLower() == normalizedEmail,
                    cancellationToken);

            if (existingEmail is not null)
            {
                return Result<CustomerRegisterResponseModel>.ConflictValidationError(
                    "An account with this email address already exists.");
            }

            var customerRole = await _database.TblRoles
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    item => item.RoleName == CustomerRoleName && item.IsActive && !item.IsDeleted,
                    cancellationToken);

            if (customerRole is null)
            {
                _logger.LogError(
                    "[Customer_Domain] RegisterAsync => Customer role is missing or inactive in database.");
                return Result<CustomerRegisterResponseModel>.SystemError(
                    "Registration is temporarily unavailable. Please try again later.");
            }

            var phone = string.IsNullOrWhiteSpace(request!.Phone) ? null : request.Phone.Trim();
            var newUser = new TblUser
            {
                FullName = request.FullName.Trim(),
                Username = username,
                Email = email,
                Phone = phone,
                Role = customerRole.RoleName,
                IsActive = true,
                IsDeleted = false,
                CreatedAt = DateTime.UtcNow,
                PasswordHash = string.Empty
            };

            newUser.PasswordHash = CustomerPasswordHasher.HashPassword(newUser, request.Password);

            _database.TblUsers.Add(newUser);
            await _database.SaveChangesAsync(cancellationToken);

            var customerInfo = MapCustomerInfo(newUser);
            var tokenResult = _jwtTokenGenerator.GenerateToken(customerInfo);

            _logger.LogInformation(
                "[Customer_Domain] RegisterAsync => Customer registration completed successfully. UserId={UserId}",
                newUser.UserId);

            return Result<CustomerRegisterResponseModel>.Success(
                new CustomerRegisterResponseModel
                {
                    AccessToken = tokenResult.AccessToken,
                    TokenType = tokenResult.TokenType,
                    ExpiresAt = tokenResult.ExpiresAt,
                    Customer = customerInfo
                },
                "Your TeeLove account has been created!");
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "[Customer_Domain] RegisterAsync => Unexpected error during customer registration.");
            return Result<CustomerRegisterResponseModel>.SystemError(
                "Unable to create your account right now. Please try again shortly.");
        }
    }

    public async Task<Result<CustomerLogoutResponseModel>> LogoutAsync(
        int userId,
        string jti,
        DateTime expiresAt,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var validation = _validationPolicy.ValidateUserId(userId);
            if (!validation.IsSuccess)
            {
                return Result<CustomerLogoutResponseModel>.UnauthorizedError(validation.Message);
            }

            if (string.IsNullOrWhiteSpace(jti))
            {
                return Result<CustomerLogoutResponseModel>.UnauthorizedError("Authentication token is invalid.");
            }

            var existingRevocation = await _database.TblRevokedTokens
                .FirstOrDefaultAsync(item => item.Jti == jti, cancellationToken);

            if (existingRevocation is null)
            {
                _database.TblRevokedTokens.Add(new TblRevokedToken
                {
                    Jti = jti,
                    UserId = userId,
                    ExpiresAt = expiresAt,
                    RevokedAt = DateTime.UtcNow
                });
                await _database.SaveChangesAsync(cancellationToken);
            }

            return Result<CustomerLogoutResponseModel>.Success(
                new CustomerLogoutResponseModel
                {
                    IsLoggedOut = true,
                    RevokedAt = DateTime.UtcNow
                },
                "You have been signed out.");
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "[Customer_Domain] LogoutAsync => Unexpected error during customer logout. UserId={UserId}",
                userId);
            return Result<CustomerLogoutResponseModel>.SystemError("Unable to sign out cleanly.");
        }
    }

    public async Task<Result<GetCurrentCustomerResponseModel>> GetCurrentCustomerAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var validation = _validationPolicy.ValidateUserId(userId);
            if (!validation.IsSuccess)
            {
                return Result<GetCurrentCustomerResponseModel>.UnauthorizedError(validation.Message);
            }

            var user = await _database.TblUsers
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    item => item.UserId == userId && !item.IsDeleted && item.IsActive,
                    cancellationToken);

            if (user is null)
            {
                return Result<GetCurrentCustomerResponseModel>.UnauthorizedError("Customer account not found.");
            }

            return Result<GetCurrentCustomerResponseModel>.Success(
                new GetCurrentCustomerResponseModel
                {
                    Customer = MapCustomerInfo(user)
                },
                "Profile loaded.");
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "[Customer_Domain] GetCurrentCustomerAsync => Unexpected error loading customer profile. UserId={UserId}",
                userId);
            return Result<GetCurrentCustomerResponseModel>.SystemError("Could not load your profile.");
        }
    }

    public async Task<Result<UpdateCustomerProfileResponseModel>> UpdateProfileAsync(
        int userId,
        UpdateCustomerProfileRequestModel request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var userIdValidation = _validationPolicy.ValidateUserId(userId);
            if (!userIdValidation.IsSuccess)
            {
                return Result<UpdateCustomerProfileResponseModel>.UnauthorizedError(userIdValidation.Message);
            }

            var validation = _validationPolicy.ValidateUpdateProfile(request);
            if (!validation.IsSuccess)
            {
                return Result<UpdateCustomerProfileResponseModel>.ValidationError(validation.Message);
            }

            var user = await _database.TblUsers
                .FirstOrDefaultAsync(item => item.UserId == userId && !item.IsDeleted && item.IsActive, cancellationToken);

            if (user is null)
            {
                return Result<UpdateCustomerProfileResponseModel>.NotFoundError("Customer account not found.");
            }

            var normalizedEmail = request.Email.Trim().ToLowerInvariant();
            var emailOwner = await _database.TblUsers
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    item => item.UserId != userId && item.Email.ToLower() == normalizedEmail,
                    cancellationToken);

            if (emailOwner is not null)
            {
                return Result<UpdateCustomerProfileResponseModel>.ConflictValidationError(
                    "Another account already uses this email address.");
            }

            user.FullName = request.FullName.Trim();
            user.Email = request.Email.Trim();
            user.Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();
            user.UpdatedAt = DateTime.UtcNow;

            await _database.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "[Customer_Domain] UpdateProfileAsync => Customer profile updated. UserId={UserId}",
                userId);

            return Result<UpdateCustomerProfileResponseModel>.Success(
                new UpdateCustomerProfileResponseModel
                {
                    Customer = MapCustomerInfo(user)
                },
                "Your profile has been updated.");
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "[Customer_Domain] UpdateProfileAsync => Failed updating customer profile. UserId={UserId}",
                userId);
            return Result<UpdateCustomerProfileResponseModel>.SystemError("Could not update your profile.");
        }
    }

    public async Task<Result<ChangeCustomerPasswordResponseModel>> ChangePasswordAsync(
        int userId,
        ChangeCustomerPasswordRequestModel request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var userIdValidation = _validationPolicy.ValidateUserId(userId);
            if (!userIdValidation.IsSuccess)
            {
                return Result<ChangeCustomerPasswordResponseModel>.UnauthorizedError(userIdValidation.Message);
            }

            var validation = _validationPolicy.ValidateChangePassword(request);
            if (!validation.IsSuccess)
            {
                return Result<ChangeCustomerPasswordResponseModel>.ValidationError(validation.Message);
            }

            var user = await _database.TblUsers
                .FirstOrDefaultAsync(item => item.UserId == userId && !item.IsDeleted && item.IsActive, cancellationToken);

            if (user is null)
            {
                return Result<ChangeCustomerPasswordResponseModel>.NotFoundError("Customer account not found.");
            }

            var verification = CustomerPasswordHasher.VerifyPassword(user, request.CurrentPassword);
            if (verification == PasswordVerificationResult.Failed)
            {
                return Result<ChangeCustomerPasswordResponseModel>.ValidationError("Current password is incorrect.");
            }

            user.PasswordHash = CustomerPasswordHasher.HashPassword(user, request.NewPassword);
            user.UpdatedAt = DateTime.UtcNow;
            await _database.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "[Customer_Domain] ChangePasswordAsync => Customer password changed. UserId={UserId}",
                userId);

            return Result<ChangeCustomerPasswordResponseModel>.Success(
                new ChangeCustomerPasswordResponseModel { IsChanged = true },
                "Your password has been updated.");
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "[Customer_Domain] ChangePasswordAsync => Failed changing password. UserId={UserId}",
                userId);
            return Result<ChangeCustomerPasswordResponseModel>.SystemError("Could not update your password.");
        }
    }

    public async Task<Result<UploadCustomerProfilePhotoResponseModel>> UpdateProfilePhotoAsync(
        int userId,
        string profileImageUrl,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var userIdValidation = _validationPolicy.ValidateUserId(userId);
            if (!userIdValidation.IsSuccess)
            {
                return Result<UploadCustomerProfilePhotoResponseModel>.UnauthorizedError(userIdValidation.Message);
            }

            if (string.IsNullOrWhiteSpace(profileImageUrl))
            {
                return Result<UploadCustomerProfilePhotoResponseModel>.ValidationError("Profile photo path is required.");
            }

            var user = await _database.TblUsers
                .FirstOrDefaultAsync(item => item.UserId == userId && !item.IsDeleted && item.IsActive, cancellationToken);

            if (user is null)
            {
                return Result<UploadCustomerProfilePhotoResponseModel>.NotFoundError("Customer account not found.");
            }

            user.ProfileImageUrl = profileImageUrl.Trim();
            user.UpdatedAt = DateTime.UtcNow;
            await _database.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "[Customer_Domain] UpdateProfilePhotoAsync => Customer profile photo updated. UserId={UserId}",
                userId);

            return Result<UploadCustomerProfilePhotoResponseModel>.Success(
                new UploadCustomerProfilePhotoResponseModel
                {
                    Customer = MapCustomerInfo(user)
                },
                "Your profile photo has been updated.");
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "[Customer_Domain] UpdateProfilePhotoAsync => Failed updating profile photo. UserId={UserId}",
                userId);
            return Result<UploadCustomerProfilePhotoResponseModel>.SystemError("Could not update your profile photo.");
        }
    }

    public async Task<bool> IsTokenRevokedAsync(string jti, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(jti))
        {
            return true;
        }

        try
        {
            var revoked = await _database.TblRevokedTokens
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.Jti == jti, cancellationToken);

            return revoked is not null;
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "[Customer_Domain] IsTokenRevokedAsync => Failed to check token revocation.");
            return true;
        }
    }

    private static CustomerUserInfoModel MapCustomerInfo(TblUser user)
    {
        return new CustomerUserInfoModel
        {
            UserId = user.UserId,
            FullName = user.FullName,
            Username = user.Username ?? string.Empty,
            Email = user.Email,
            Phone = user.Phone,
            ProfileImageUrl = user.ProfileImageUrl,
            Role = user.Role,
            IsActive = user.IsActive
        };
    }
}
