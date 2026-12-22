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

public sealed class GetCustomerRewardsRequestModel
{
}

public sealed class CustomerRewardItemModel
{
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public decimal PointCost { get; set; }

    public int StockQuantity { get; set; }

    public bool IsActive { get; set; }
}

public sealed class GetCustomerRewardsResponseModel
{
    public bool IsEnabled { get; set; }

    public decimal CurrentBalance { get; set; }

    public IReadOnlyList<CustomerRewardItemModel> Rewards { get; set; } = Array.Empty<CustomerRewardItemModel>();
}

public sealed class ClaimCustomerRewardRequestModel
{
    public string RewardId { get; set; } = string.Empty;
}

public sealed class ClaimCustomerRewardResponseModel
{
    public string RewardId { get; set; } = string.Empty;

    public decimal UpdatedBalance { get; set; }

    public decimal LifetimePoints { get; set; }
}

public sealed class SubmitContactFeedbackRequestModel
{
    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Subject { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;
}

public sealed class SubmitContactFeedbackResponseModel
{
    public int FeedbackId { get; set; }

    public string FullName { get; set; } = string.Empty;
}
