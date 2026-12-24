using Customer_Domain.Features.Customer.Notifications;
using Customer_Model.Features.Notifications;
using Xunit;

namespace Customer_Domain_Test;

public sealed class CustomerNotificationTests
{
    [Fact]
    public void ValidateSubscribeTopic_AcceptsValidTokenAndTopicAndRejectsInvalidInputs()
    {
        var policy = new CustomerNotificationValidationPolicy();

        Assert.False(policy.ValidateSubscribeTopic(null).IsSuccess);
        Assert.False(policy.ValidateSubscribeTopic(new SubscribeNotificationTopicRequestModel
        {
            DeviceToken = "",
            Topic = "all_customers"
        }).IsSuccess);
        Assert.False(policy.ValidateSubscribeTopic(new SubscribeNotificationTopicRequestModel
        {
            DeviceToken = "invalid token",
            Topic = "all_customers"
        }).IsSuccess);
        Assert.False(policy.ValidateSubscribeTopic(new SubscribeNotificationTopicRequestModel
        {
            DeviceToken = "fcm_token_abc123:XYZ",
            Topic = "all customers"
        }).IsSuccess);
        Assert.False(policy.ValidateSubscribeTopic(new SubscribeNotificationTopicRequestModel
        {
            DeviceToken = "fcm_token_abc123:XYZ",
            Topic = "မြန်မာ"
        }).IsSuccess);

        Assert.True(policy.ValidateSubscribeTopic(new SubscribeNotificationTopicRequestModel
        {
            DeviceToken = "fcm_token_abc123:XYZ",
            Topic = "all_customers"
        }).IsSuccess);
    }
}
