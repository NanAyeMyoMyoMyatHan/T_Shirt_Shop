namespace Customer_Domain.Features.Customer.Profile;

public sealed class CustomerLoyaltyOptions
{
    public const string SectionName = "ThirdPartyApi";

    public bool Enabled { get; set; }
    public string BaseUrl { get; set; } = string.Empty;
    public string SystemId { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public string EventKey { get; set; } = "order_completed";
}
