using Microsoft.EntityFrameworkCore;
using T_Shirt_Shop_Database.AppDbContextModels;
using T_Shirt_Shop_Model.Features.Users;
using T_Shirt_Shop_Shared;

namespace T_Shirt_Shop_Domain.Features.User;

public interface IUserService
{
    Task<Result<CreateUserResponseModel>> CreateUserAsync(CreateUserRequestModel request);

    Task<Result<GetUserResponseModel>> GetUserAsync(GetUserRequestModel request);

    Task<Result<UpdateUserResponseModel>> UpdateUserAsync(UpdateUserRequestModel request);

    Task<Result<DeleteUserResponseModel>> DeleteUserAsync(DeleteUserRequestModel request);

    Task<Result<GetUsersPagedListResponseModel>> GetUsersPagedListAsync(GetUsersPagedListRequestModel request);
}

public sealed class UserServices : IUserService
{
    private const string CustomerRole = "Customer";
    private readonly AppDbContext _database;
    private readonly UserValidationPolicy _validationPolicy;

    public UserServices(AppDbContext database, UserValidationPolicy validationPolicy)
    {
        _database = database;
        _validationPolicy = validationPolicy;
    }

    public async Task<Result<CreateUserResponseModel>> CreateUserAsync(CreateUserRequestModel request)
    {
        try
        {
            var validation = _validationPolicy.ValidateCreate(request);
            if (!validation.IsSuccess)
            {
                return Result<CreateUserResponseModel>.ValidationError(validation.Message);
            }

            var email = request.Email.Trim();
            var emailExists = await _database.TblUsers
                .AnyAsync(user => !user.IsDeleted && user.Email == email);
            if (emailExists)
            {
                return Result<CreateUserResponseModel>.ConflictValidationError("An account with this email already exists.");
            }

            var user = new TblUser
            {
                FullName = request.FullName.Trim(),
                Email = email,
                Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim(),
                Role = CustomerRole,
                IsDeleted = false,
                CreatedAt = DateTime.UtcNow
            };
            user.PasswordHash = UserPasswordHasher.HashPassword(user, request.Password);

            _database.TblUsers.Add(user);
            await _database.SaveChangesAsync();

            return Result<CreateUserResponseModel>.Success(
                ToResponse<CreateUserResponseModel>(user),
                "User account created successfully.");
        }
        catch
        {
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
        catch
        {
            return Result<GetUserResponseModel>.SystemError("Could not retrieve the user. Please try again.");
        }
    }

    public async Task<Result<UpdateUserResponseModel>> UpdateUserAsync(UpdateUserRequestModel request)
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

            var email = request.Email.Trim();
            var emailExists = await _database.TblUsers.AnyAsync(item =>
                item.UserId != request.UserId && !item.IsDeleted && item.Email == email);
            if (emailExists)
            {
                return Result<UpdateUserResponseModel>.ConflictValidationError("This email is already used by another user.");
            }

            user.FullName = request.FullName.Trim();
            user.Email = email;
            user.Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();
            user.UpdatedAt = DateTime.UtcNow;

            await _database.SaveChangesAsync();

            return Result<UpdateUserResponseModel>.Success(
                ToResponse<UpdateUserResponseModel>(user),
                "User updated successfully.");
        }
        catch
        {
            return Result<UpdateUserResponseModel>.SystemError("Could not update the user. Please try again.");
        }
    }

    public async Task<Result<DeleteUserResponseModel>> DeleteUserAsync(DeleteUserRequestModel request)
    {
        try
        {
            var validation = _validationPolicy.ValidateUserId(request.UserId);
            if (!validation.IsSuccess)
            {
                return Result<DeleteUserResponseModel>.ValidationError(validation.Message);
            }

            var user = await _database.TblUsers
                .FirstOrDefaultAsync(item => item.UserId == request.UserId && !item.IsDeleted);
            if (user is null)
            {
                return Result<DeleteUserResponseModel>.NotFoundError("User was not found.");
            }

            user.IsDeleted = true;
            user.DeletedAt = DateTime.UtcNow;
            user.UpdatedAt = DateTime.UtcNow;
            await _database.SaveChangesAsync();

            var response = new DeleteUserResponseModel { UserId = user.UserId, IsDeleted = true };
            return Result<DeleteUserResponseModel>.Success(response, "User deleted successfully.");
        }
        catch
        {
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

            var pageNo = request.PageNo.NormalizePageNo();
            var query = _database.TblUsers.AsNoTracking().Where(user => !user.IsDeleted);

            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
            {
                var searchTerm = request.SearchTerm.Trim();
                query = query.Where(user => user.FullName.Contains(searchTerm) || user.Email.Contains(searchTerm));
            }

            if (!string.IsNullOrWhiteSpace(request.Role))
            {
                var role = request.Role.Trim();
                query = query.Where(user => user.Role == role);
            }

            var totalCount = await query.CountAsync();
            var items = await query
                .OrderByDescending(user => user.CreatedAt)
                .ThenBy(user => user.UserId)
                .Skip(pageNo.GetPageOffset(request.PageSize))
                .Take(request.PageSize)
                .Select(user => new UserResponseModel
                {
                    UserId = user.UserId,
                    FullName = user.FullName,
                    Email = user.Email,
                    Phone = user.Phone,
                    Role = user.Role,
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
        catch
        {
            return Result<GetUsersPagedListResponseModel>.SystemError("Could not retrieve the user list. Please try again.");
        }
    }

    private static TResponse ToResponse<TResponse>(TblUser user)
        where TResponse : UserResponseModel, new()
    {
        return new TResponse
        {
            UserId = user.UserId,
            FullName = user.FullName,
            Email = user.Email,
            Phone = user.Phone,
            Role = user.Role,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt
        };
    }
}

