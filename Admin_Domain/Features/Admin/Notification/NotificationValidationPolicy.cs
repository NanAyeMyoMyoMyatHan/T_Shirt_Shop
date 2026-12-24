using System.Text.RegularExpressions;
using Admin_Model.Features.Notifications;
using T_Shirt_Shop_Shared;

namespace Admin_Domain.Features.Admin.Notification;

public sealed partial class NotificationValidationPolicy
{
    [GeneratedRegex(@"^[\x21-\x7E]+$")]
    private static partial Regex AllowedDeviceTokenPattern();

    [GeneratedRegex(@"^[A-Za-z0-9\-_.~%]+$")]
    private static partial Regex AllowedTopicPattern();

    public Result<bool> ValidateSendToDevice(SendNotificationToDeviceRequestModel? request)
    {
        try
        {
            if (request is null)
            {
                return Result<bool>.ValidationError("Notification details are required.");
            }

            var deviceToken = request.DeviceToken?.Trim();
            if (string.IsNullOrWhiteSpace(deviceToken) || !AllowedDeviceTokenPattern().IsMatch(deviceToken))
            {
                return Result<bool>.ValidationError("Please provide a valid device token without spaces.");
            }

            return ValidateContent(request.Title, request.Body);
        }
        catch
        {
            return Result<bool>.SystemError("Could not validate notification details.");
        }
    }

    public Result<bool> ValidateSendToTopic(SendNotificationToTopicRequestModel? request)
    {
        try
        {
            if (request is null)
            {
                return Result<bool>.ValidationError("Notification details are required.");
            }

            var topic = request.Topic?.Trim();
            if (string.IsNullOrWhiteSpace(topic) || !AllowedTopicPattern().IsMatch(topic))
            {
                return Result<bool>.ValidationError(
                    "Topic is required and must contain only English letters, numbers, or - _ . ~ % without spaces.");
            }

            return ValidateContent(request.Title, request.Body);
        }
        catch
        {
            return Result<bool>.SystemError("Could not validate notification details.");
        }
    }

    public Result<bool> ValidateSendToUser(SendNotificationToUserRequestModel? request)
    {
        try
        {
            if (request is null)
            {
                return Result<bool>.ValidationError("Notification details are required.");
            }

            if (request.UserId <= 0)
            {
                return Result<bool>.ValidationError("Please select a customer.");
            }

            return ValidateContent(request.Title, request.Body);
        }
        catch
        {
            return Result<bool>.SystemError("Could not validate notification details.");
        }
    }

    private static Result<bool> ValidateContent(string? title, string? body)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return Result<bool>.ValidationError("Notification title is required.");
        }

        if (string.IsNullOrWhiteSpace(body))
        {
            return Result<bool>.ValidationError("Notification message is required.");
        }

        return Result<bool>.Success(true);
    }
}
