namespace Customer_Model.Features.Notifications;

public sealed class SubscribeNotificationTopicRequestModel
{
    public string DeviceToken { get; set; } = string.Empty;

    public string Topic { get; set; } = "all_customers";
}

public sealed class SubscribeNotificationTopicResponseModel
{
    public string Topic { get; set; } = string.Empty;

    public bool IsSubscribed { get; set; }
}
