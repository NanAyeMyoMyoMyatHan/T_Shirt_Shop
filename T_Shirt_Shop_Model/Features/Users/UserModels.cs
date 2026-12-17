using T_Shirt_Shop_Shared;

namespace T_Shirt_Shop_Model.Features.Users;

public sealed class CreateUserRequestModel
{
    public string FullName { get; set; } = string.Empty;
    public string? Username { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string Role { get; set; } = "Customer";
    public bool IsActive { get; set; } = true;
}

public sealed class UpdateUserRequestModel
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? Username { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string Role { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}

public sealed class GetUserRequestModel
{
    public int UserId { get; set; }
}

public sealed class DeleteUserRequestModel
{
    public int UserId { get; set; }
}

public sealed class GetUsersPagedListRequestModel
{
    public int PageNo { get; set; } = DevCode.DefaultPageNo;
    public int PageSize { get; set; } = DevCode.DefaultPageSize;
    public string? SearchTerm { get; set; }
    public string? Role { get; set; }
}

public sealed class GetRolesRequestModel
{
}

public sealed class RoleOptionModel
{
    public int RoleId { get; set; }
    public string RoleName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsAdminAccess { get; set; }
}

public sealed class GetRolesResponseModel
{
    public IReadOnlyList<RoleOptionModel> Roles { get; set; } = Array.Empty<RoleOptionModel>();
}

public class UserResponseModel
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? Username { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string Role { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public sealed class CreateUserResponseModel : UserResponseModel { }
public sealed class GetUserResponseModel : UserResponseModel { }
public sealed class UpdateUserResponseModel : UserResponseModel { }

public sealed class DeleteUserResponseModel
{
    public int UserId { get; set; }
    public bool IsDeleted { get; set; }
}

public sealed class GetUsersPagedListResponseModel
{
    public IReadOnlyList<UserResponseModel> Items { get; set; } = Array.Empty<UserResponseModel>();
    public int TotalCount { get; set; }
    public int PageNo { get; set; }
    public int PageSize { get; set; }
}
