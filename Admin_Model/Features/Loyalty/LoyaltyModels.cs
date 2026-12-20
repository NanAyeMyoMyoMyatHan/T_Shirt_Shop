using System.Text.Json.Serialization;

namespace Admin_Model.Features.Loyalty;

public sealed class AwardLoyaltyPointsRequestModel
{
    [JsonPropertyName("eventKey")]
    public string EventKey { get; set; } = string.Empty;

    [JsonPropertyName("externalUserId")]
    public string ExternalUserId { get; set; } = string.Empty;

    [JsonPropertyName("customerAmount")]
    public decimal CustomerAmount { get; set; }

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("email")]
    public string? Email { get; set; }

    [JsonPropertyName("fullName")]
    public string? FullName { get; set; }

    [JsonPropertyName("mobile")]
    public string? Mobile { get; set; }

    [JsonPropertyName("referenceId")]
    public string? ReferenceId { get; set; }
}

public sealed class AwardLoyaltyPointsResponseModel
{
    [JsonPropertyName("currentBalance")]
    public decimal CurrentBalance { get; set; }
}

public sealed class GetLoyaltySettingsRequestModel
{
}

public sealed class LoyaltySettingsResponseModel
{
    public bool IsEnabled { get; set; }
    public bool ConfigEnabled { get; set; }
    public bool DatabaseEnabled { get; set; }
    public string EventKey { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
}

public sealed class UpdateLoyaltyStatusRequestModel
{
    public bool IsEnabled { get; set; }
}

public sealed class UpdateLoyaltyStatusResponseModel
{
    public bool IsEnabled { get; set; }
    public bool ConfigEnabled { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class GetCustomerLoyaltyPointsRequestModel
{
    public string? SearchTerm { get; set; }
    public int PageNo { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public sealed class CustomerLoyaltyPointItemModel
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? AccountId { get; set; }
    public decimal CurrentBalance { get; set; }
    public decimal LifetimePoints { get; set; }
    public DateTime? LastSyncedAt { get; set; }
}

public sealed class GetCustomerLoyaltyPointsResponseModel
{
    public List<CustomerLoyaltyPointItemModel> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int PageNo { get; set; }
    public int PageSize { get; set; }
}

public sealed class LookupCustomerBalanceRequestModel
{
    public int UserId { get; set; }
}

public sealed class LookupCustomerBalanceResponseModel
{
    [JsonPropertyName("accountId")]
    public string AccountId { get; set; } = string.Empty;

    [JsonPropertyName("externalUserId")]
    public string ExternalUserId { get; set; } = string.Empty;

    [JsonPropertyName("fullName")]
    public string? FullName { get; set; }

    [JsonPropertyName("currentBalance")]
    public decimal CurrentBalance { get; set; }

    [JsonPropertyName("lifetimePoints")]
    public decimal LifetimePoints { get; set; }
}

public sealed class GetActiveRewardsRequestModel
{
}

public sealed class LoyaltyRewardItemModel
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("systemId")]
    public string SystemId { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("pointCost")]
    public decimal PointCost { get; set; }

    [JsonPropertyName("stockQuantity")]
    public int StockQuantity { get; set; }

    [JsonPropertyName("isActive")]
    public bool IsActive { get; set; }
}

public sealed class GetActiveRewardsResponseModel
{
    public List<LoyaltyRewardItemModel> Items { get; set; } = new();
}

public sealed class ClaimLoyaltyRewardRequestModel
{
    public int UserId { get; set; }
    public string RewardId { get; set; } = string.Empty;
    public string? ReferenceId { get; set; }
}

public sealed class ClaimLoyaltyRewardResponseModel
{
    public bool Success { get; set; }
    public decimal UpdatedBalance { get; set; }
    public decimal LifetimePoints { get; set; }
}
