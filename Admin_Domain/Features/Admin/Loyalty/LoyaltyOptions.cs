namespace Admin_Domain.Features.Admin.Loyalty;

public sealed class LoyaltyOptions
{
    public const string SectionName = "ThirdPartyApi";

    public bool Enabled { get; set; } = true;

    public string BaseUrl { get; set; } = string.Empty;

    public string SystemId { get; set; } = string.Empty;

    public string ApiKey { get; set; } = string.Empty;

    public string EventKey { get; set; } = "order_completed";

    public string FirstTimeEventKey { get; set; } = "First_Time";

    public decimal OrderCompletedMinimumAmount { get; set; } = 1_000_000m;
}
