namespace Customer_Model.Features.Profile;

public sealed class GetCustomerAddressesRequestModel
{
}

public sealed class GetCustomerAddressesResponseModel
{
    public IReadOnlyList<CustomerAddressModel> Addresses { get; set; } = Array.Empty<CustomerAddressModel>();
}

public sealed class CustomerAddressModel
{
    public int AddressId { get; set; }

    public string AddressLabel { get; set; } = string.Empty;

    public string RecipientName { get; set; } = string.Empty;

    public string PhoneNumber { get; set; } = string.Empty;

    public string AddressLine { get; set; } = string.Empty;

    public string Township { get; set; } = string.Empty;

    public string City { get; set; } = string.Empty;

    public string StateOrRegion { get; set; } = string.Empty;

    public string? PostalCode { get; set; }

    public bool IsDefault { get; set; }
}

public sealed class SaveCustomerAddressRequestModel
{
    public int? AddressId { get; set; }

    public string AddressLabel { get; set; } = "Home";

    public string RecipientName { get; set; } = string.Empty;

    public string PhoneNumber { get; set; } = string.Empty;

    public string AddressLine { get; set; } = string.Empty;

    public string Township { get; set; } = string.Empty;

    public string City { get; set; } = string.Empty;

    public string StateOrRegion { get; set; } = string.Empty;

    public string? PostalCode { get; set; }

    public bool IsDefault { get; set; }
}

public sealed class SaveCustomerAddressResponseModel
{
    public CustomerAddressModel Address { get; set; } = new();
}

public sealed class DeleteCustomerAddressRequestModel
{
    public int AddressId { get; set; }
}

public sealed class DeleteCustomerAddressResponseModel
{
    public bool IsDeleted { get; set; }
}

public sealed class GetCustomerLoyaltyRequestModel
{
}

public sealed class GetCustomerLoyaltyResponseModel
{
    public bool IsEnabled { get; set; } = true;

    public decimal CurrentBalance { get; set; }

    public decimal LifetimePoints { get; set; }

    public decimal RedeemedPoints { get; set; }

    public string TierName { get; set; } = "Warm Member";

    public DateTime? LastSyncedAt { get; set; }
}
