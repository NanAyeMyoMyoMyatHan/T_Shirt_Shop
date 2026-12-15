namespace T_Shirt_Shop_Model.Features.UserAddresses;

public sealed class CreateUserAddressRequestModel
{
    public int UserId { get; set; }
    public string RecipientName { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string AddressLine { get; set; } = string.Empty;
    public string Township { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string StateOrRegion { get; set; } = string.Empty;
    public string? PostalCode { get; set; }
    public string AddressLabel { get; set; } = "Home";
    public bool IsDefault { get; set; }
}

public sealed class UpdateUserAddressRequestModel
{
    public int AddressId { get; set; }
    public string RecipientName { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string AddressLine { get; set; } = string.Empty;
    public string Township { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string StateOrRegion { get; set; } = string.Empty;
    public string? PostalCode { get; set; }
    public string AddressLabel { get; set; } = "Home";
    public bool IsDefault { get; set; }
}

public sealed class GetUserAddressRequestModel
{
    public int AddressId { get; set; }
}

public class UserAddressResponseModel
{
    public int AddressId { get; set; }
    public int UserId { get; set; }
    public string RecipientName { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string AddressLine { get; set; } = string.Empty;
    public string Township { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string StateOrRegion { get; set; } = string.Empty;
    public string? PostalCode { get; set; }
    public string AddressLabel { get; set; } = string.Empty;
    public bool IsDefault { get; set; }
}

public sealed class CreateUserAddressResponseModel : UserAddressResponseModel { }
public sealed class GetUserAddressResponseModel : UserAddressResponseModel { }
public sealed class UpdateUserAddressResponseModel : UserAddressResponseModel { }


