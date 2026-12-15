using T_Shirt_Shop_Shared;

namespace T_Shirt_Shop_Model.Features.Users;

public sealed class CreateUserRequestModel
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string? Phone { get; set; }
}

public sealed class UpdateUserRequestModel
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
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

public class UserResponseModel
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string Role { get; set; } = string.Empty;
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



