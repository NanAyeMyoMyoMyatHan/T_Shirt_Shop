using System.Text.RegularExpressions;
using Customer_Model.Features.Notifications;
using T_Shirt_Shop_Shared;

namespace Customer_Domain.Features.Customer.Notifications;

public sealed partial class CustomerNotificationValidationPolicy
{
    [GeneratedRegex(@"^[\x21-\x7E]+$")]
    private static partial Regex AllowedDeviceTokenPattern();

    [GeneratedRegex(@"^[A-Za-z0-9\-_.~%]+$")]
    private static partial Regex AllowedTopicPattern();

    public Result<bool> ValidateSubscribeTopic(SubscribeNotificationTopicRequestModel? request)
    {
        try
        {
            if (request is null)
            {
                return Result<bool>.ValidationError("Notification subscription details are required.");
            }

            var token = request.DeviceToken?.Trim();
            if (string.IsNullOrWhiteSpace(token) || !AllowedDeviceTokenPattern().IsMatch(token))
            {
                return Result<bool>.ValidationError("Please provide a valid device token without spaces.");
            }

            var topic = request.Topic?.Trim();
            if (string.IsNullOrWhiteSpace(topic) || !AllowedTopicPattern().IsMatch(topic))
            {
                return Result<bool>.ValidationError(
                    "Topic is required and must contain only English letters, numbers, or - _ . ~ % without spaces.");
            }

            return Result<bool>.Success(true);
        }
        catch
        {
            return Result<bool>.SystemError("Could not validate notification subscription details.");
        }
    }
}
