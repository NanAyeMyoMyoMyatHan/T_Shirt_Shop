namespace Admin_Model.Features.Notifications;

public sealed class SendNotificationToDeviceRequestModel
{
    public string DeviceToken { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    public Dictionary<string, string>? Data { get; set; }
}

public sealed class SendNotificationToDeviceResponseModel
{
    public string MessageId { get; set; } = string.Empty;
}

public sealed class SendNotificationToTopicRequestModel
{
    public string Topic { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    public Dictionary<string, string>? Data { get; set; }
}

public sealed class SendNotificationToTopicResponseModel
{
    public string MessageId { get; set; } = string.Empty;

    public string Topic { get; set; } = string.Empty;
}

public sealed class GetNotificationCustomersRequestModel
{
}

public sealed class NotificationTargetCustomerModel
{
    public int UserId { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string? Phone { get; set; }

    public int DeviceCount { get; set; }

    public DateTime LastActiveAt { get; set; }
}

public sealed class GetNotificationCustomersResponseModel
{
    public IReadOnlyList<NotificationTargetCustomerModel> Customers { get; set; } = Array.Empty<NotificationTargetCustomerModel>();
}

public sealed class SendNotificationToUserRequestModel
{
    public int UserId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    public Dictionary<string, string>? Data { get; set; }
}

public sealed class SendNotificationToUserResponseModel
{
    public int UserId { get; set; }

    public int SentCount { get; set; }

    public int FailedCount { get; set; }
}
