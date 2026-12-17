using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using T_Shirt_Shop_Database.AppDbContextModels;
using T_Shirt_Shop_Model.Features.Users;
using T_Shirt_Shop_Shared;

namespace T_Shirt_Shop_Domain.Features.Admin.User;

public interface IUserService
{
    Task<Result<CreateUserResponseModel>> CreateUserAsync(CreateUserRequestModel request);

    Task<Result<GetUserResponseModel>> GetUserAsync(GetUserRequestModel request);

    Task<Result<UpdateUserResponseModel>> UpdateUserAsync(UpdateUserRequestModel request, int actingUserId = 0);

    Task<Result<DeleteUserResponseModel>> DeleteUserAsync(DeleteUserRequestModel request, int actingUserId = 0);

    Task<Result<GetUsersPagedListResponseModel>> GetUsersPagedListAsync(GetUsersPagedListRequestModel request);

    Task<Result<GetRolesResponseModel>> GetActiveRolesAsync(GetRolesRequestModel request);
}

public sealed class UserServices : IUserService
{
    private readonly AppDbContext _database;
    private readonly UserValidationPolicy _validationPolicy;
    private readonly ILogger<UserServices> _logger;

    public UserServices(
        AppDbContext database,
        UserValidationPolicy validationPolicy,
        ILogger<UserServices> logger)
    {
        _database = database;
        _validationPolicy = validationPolicy;
        _logger = logger;
    }

    public async Task<Result<CreateUserResponseModel>> CreateUserAsync(CreateUserRequestModel request)
    {
        try
        {
            _logger.LogInformation("[T_Shirt_Shop_Domain] CreateUserAsync => User creation started.");

            var validation = _validationPolicy.ValidateCreate(request);
            if (!validation.IsSuccess)
            {
                return Result<CreateUserResponseModel>.ValidationError(validation.Message);
            }

            var requestedRole = request.Role.Trim();
            var roleEntity = await _database.TblRoles
                .AsNoTracking()
                .FirstOrDefaultAsync(role => !role.IsDeleted && role.IsActive && role.RoleName == requestedRole);

            if (roleEntity is null)
            {
                return Result<CreateUserResponseModel>.ValidationError("Selected role is invalid or inactive.");
            }

            var username = string.IsNullOrWhiteSpace(request.Username) ? null : request.Username.Trim();
            if (roleEntity.IsAdminAccess && string.IsNullOrWhiteSpace(username))
            {
                return Result<CreateUserResponseModel>.ValidationError(
                    "Username is required for roles with admin portal access.");
            }

            var email = request.Email.Trim();
            var emailExists = await _database.TblUsers
                .AnyAsync(user => !user.IsDeleted && user.Email == email);
            if (emailExists)
            {
                return Result<CreateUserResponseModel>.ConflictValidationError("An account with this email already exists.");
            }

            if (!string.IsNullOrWhiteSpace(username))
            {
                var usernameExists = await _database.TblUsers
                    .AnyAsync(user => !user.IsDeleted && user.Username == username);
                if (usernameExists)
                {
                    return Result<CreateUserResponseModel>.ConflictValidationError("This username is already taken.");
                }
            }

            var user = new TblUser
            {
                FullName = request.FullName.Trim(),
                Username = username,
                Email = email,
                Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim(),
                Role = roleEntity.RoleName,
                IsActive = request.IsActive,
                IsDeleted = false,
                CreatedAt = DateTime.UtcNow
            };
            user.PasswordHash = UserPasswordHasher.HashPassword(user, request.Password);

            _database.TblUsers.Add(user);
            await _database.SaveChangesAsync();

            _logger.LogInformation(
                "[T_Shirt_Shop_Domain] CreateUserAsync => User created successfully. UserId={UserId}, Role={Role}",
                user.UserId,
                user.Role);

            return Result<CreateUserResponseModel>.Success(
                ToResponse<CreateUserResponseModel>(user),
                "User account created successfully.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[T_Shirt_Shop_Domain] CreateUserAsync => Failed to create user.");
            return Result<CreateUserResponseModel>.SystemError("Could not create the user. Please try again.");
        }
    }

    public async Task<Result<GetUserResponseModel>> GetUserAsync(GetUserRequestModel request)
    {
        try
        {
            var validation = _validationPolicy.ValidateUserId(request.UserId);
            if (!validation.IsSuccess)
            {
                return Result<GetUserResponseModel>.ValidationError(validation.Message);
            }

            var user = await _database.TblUsers
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.UserId == request.UserId && !item.IsDeleted);

            return user is null
                ? Result<GetUserResponseModel>.NotFoundError("User was not found.")
                : Result<GetUserResponseModel>.Success(ToResponse<GetUserResponseModel>(user));
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "[T_Shirt_Shop_Domain] GetUserAsync => Failed to retrieve user. UserId={UserId}",
                request.UserId);
            return Result<GetUserResponseModel>.SystemError("Could not retrieve the user. Please try again.");
        }
    }

    public async Task<Result<UpdateUserResponseModel>> UpdateUserAsync(
        UpdateUserRequestModel request,
        int actingUserId = 0)
    {
        try
        {
            var validation = _validationPolicy.ValidateUpdate(request);
            if (!validation.IsSuccess)
            {
                return Result<UpdateUserResponseModel>.ValidationError(validation.Message);
            }

            var user = await _database.TblUsers
                .FirstOrDefaultAsync(item => item.UserId == request.UserId && !item.IsDeleted);
            if (user is null)
            {
                return Result<UpdateUserResponseModel>.NotFoundError("User was not found.");
            }

            var requestedRole = request.Role.Trim();
            var roleEntity = await _database.TblRoles
                .AsNoTracking()
                .FirstOrDefaultAsync(role => !role.IsDeleted && role.IsActive && role.RoleName == requestedRole);

            if (roleEntity is null)
            {
                return Result<UpdateUserResponseModel>.ValidationError("Selected role is invalid or inactive.");
            }

            var username = string.IsNullOrWhiteSpace(request.Username) ? null : request.Username.Trim();
            if (roleEntity.IsAdminAccess && string.IsNullOrWhiteSpace(username))
            {
                return Result<UpdateUserResponseModel>.ValidationError(
                    "Username is required for roles with admin portal access.");
            }

            if (actingUserId > 0 && user.UserId == actingUserId)
            {
                if (!request.IsActive)
                {
                    return Result<UpdateUserResponseModel>.ValidationError(
                        "You cannot disable your own signed-in account.");
                }

                if (!roleEntity.IsAdminAccess)
                {
                    return Result<UpdateUserResponseModel>.ValidationError(
                        "You cannot remove admin portal access from your own signed-in account.");
                }
            }

            var email = request.Email.Trim();
            var emailExists = await _database.TblUsers.AnyAsync(item =>
                item.UserId != request.UserId && !item.IsDeleted && item.Email == email);
            if (emailExists)
            {
                return Result<UpdateUserResponseModel>.ConflictValidationError("This email is already used by another user.");
            }

            if (!string.IsNullOrWhiteSpace(username))
            {
                var usernameExists = await _database.TblUsers.AnyAsync(item =>
                    item.UserId != request.UserId && !item.IsDeleted && item.Username == username);
                if (usernameExists)
                {
                    return Result<UpdateUserResponseModel>.ConflictValidationError("This username is already taken.");
                }
            }

            user.FullName = request.FullName.Trim();
            user.Username = username;
            user.Email = email;
            user.Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();
            user.Role = roleEntity.RoleName;
            user.IsActive = request.IsActive;
            user.UpdatedAt = DateTime.UtcNow;

            await _database.SaveChangesAsync();

            _logger.LogInformation(
                "[T_Shirt_Shop_Domain] UpdateUserAsync => User updated successfully. UserId={UserId}, Role={Role}",
                user.UserId,
                user.Role);

            return Result<UpdateUserResponseModel>.Success(
                ToResponse<UpdateUserResponseModel>(user),
                "User updated successfully.");
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "[T_Shirt_Shop_Domain] UpdateUserAsync => Failed to update user. UserId={UserId}",
                request.UserId);
            return Result<UpdateUserResponseModel>.SystemError("Could not update the user. Please try again.");
        }
    }

    public async Task<Result<DeleteUserResponseModel>> DeleteUserAsync(
        DeleteUserRequestModel request,
        int actingUserId = 0)
    {
        try
        {
            var validation = _validationPolicy.ValidateUserId(request.UserId);
            if (!validation.IsSuccess)
            {
                return Result<DeleteUserResponseModel>.ValidationError(validation.Message);
            }

            if (actingUserId > 0 && request.UserId == actingUserId)
            {
                return Result<DeleteUserResponseModel>.ValidationError(
                    "You cannot delete your own signed-in account.");
            }

            var user = await _database.TblUsers
                .FirstOrDefaultAsync(item => item.UserId == request.UserId && !item.IsDeleted);
            if (user is null)
            {
                return Result<DeleteUserResponseModel>.NotFoundError("User was not found.");
            }

            user.IsDeleted = true;
            user.IsActive = false;
            user.DeletedAt = DateTime.UtcNow;
            user.DeletedBy = actingUserId > 0 ? actingUserId : null;
            user.UpdatedAt = DateTime.UtcNow;
            await _database.SaveChangesAsync();

            _logger.LogInformation(
                "[T_Shirt_Shop_Domain] DeleteUserAsync => User deleted successfully. UserId={UserId}",
                user.UserId);

            var response = new DeleteUserResponseModel { UserId = user.UserId, IsDeleted = true };
            return Result<DeleteUserResponseModel>.Success(response, "User deleted successfully.");
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "[T_Shirt_Shop_Domain] DeleteUserAsync => Failed to delete user. UserId={UserId}",
                request.UserId);
            return Result<DeleteUserResponseModel>.SystemError("Could not delete the user. Please try again.");
        }
    }

    public async Task<Result<GetUsersPagedListResponseModel>> GetUsersPagedListAsync(
        GetUsersPagedListRequestModel request)
    {
        try
        {
            var pageSizeValidation = request.PageSize.ValidatePageSize();
            if (!pageSizeValidation.IsSuccess)
            {
                return Result<GetUsersPagedListResponseModel>.ValidationError(pageSizeValidation.Message);
            }

            var query = _database.TblUsers.AsNoTracking().Where(user => !user.IsDeleted);

            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
            {
                var searchTerm = request.SearchTerm.Trim();
                query = query.Where(user =>
                    user.FullName.Contains(searchTerm)
                    || user.Email.Contains(searchTerm)
                    || (user.Username != null && user.Username.Contains(searchTerm)));
            }

            if (!string.IsNullOrWhiteSpace(request.Role))
            {
                var role = request.Role.Trim();
                query = query.Where(user => user.Role == role);
            }

            var totalCount = await query.CountAsync();
            var pageNo = request.PageNo.ClampPageNo(totalCount, request.PageSize);
            var items = await query
                .OrderByDescending(user => user.CreatedAt)
                .ThenBy(user => user.UserId)
                .Skip(pageNo.GetPageOffset(request.PageSize))
                .Take(request.PageSize)
                .Select(user => new UserResponseModel
                {
                    UserId = user.UserId,
                    FullName = user.FullName,
                    Username = user.Username,
                    Email = user.Email,
                    Phone = user.Phone,
                    Role = user.Role,
                    IsActive = user.IsActive,
                    CreatedAt = user.CreatedAt,
                    UpdatedAt = user.UpdatedAt
                })
                .ToListAsync();

            var response = new GetUsersPagedListResponseModel
            {
                Items = items,
                TotalCount = totalCount,
                PageNo = pageNo,
                PageSize = request.PageSize
            };

            return Result<GetUsersPagedListResponseModel>.Success(response);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[T_Shirt_Shop_Domain] GetUsersPagedListAsync => Failed to retrieve user list.");
            return Result<GetUsersPagedListResponseModel>.SystemError("Could not retrieve the user list. Please try again.");
        }
    }

    public async Task<Result<GetRolesResponseModel>> GetActiveRolesAsync(GetRolesRequestModel request)
    {
        try
        {
            var roles = await _database.TblRoles
                .AsNoTracking()
                .Where(role => !role.IsDeleted && role.IsActive)
                .OrderBy(role => role.RoleId)
                .Select(role => new RoleOptionModel
                {
                    RoleId = role.RoleId,
                    RoleName = role.RoleName,
                    Description = role.Description,
                    IsAdminAccess = role.IsAdminAccess
                })
                .ToListAsync();

            return Result<GetRolesResponseModel>.Success(new GetRolesResponseModel
            {
                Roles = roles
            });
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[T_Shirt_Shop_Domain] GetActiveRolesAsync => Failed to load roles.");
            return Result<GetRolesResponseModel>.SystemError("Could not load roles. Please try again.");
        }
    }

    private static TResponse ToResponse<TResponse>(TblUser user)
        where TResponse : UserResponseModel, new()
    {
        return new TResponse
        {
            UserId = user.UserId,
            FullName = user.FullName,
            Username = user.Username,
            Email = user.Email,
            Phone = user.Phone,
            Role = user.Role,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt
        };
    }
}
