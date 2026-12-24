using Admin_Domain.Features.Admin.Notification;
using Admin_Model.Features.Notifications;
using Xunit;

namespace Admin_Domain_Test;

public sealed class NotificationTests
{
    [Fact]
    public void ValidateSendToDevice_AcceptsValidRequestAndRejectsInvalidInputs()
    {
        var policy = new NotificationValidationPolicy();

        Assert.False(policy.ValidateSendToDevice(null).IsSuccess);
        Assert.False(policy.ValidateSendToDevice(new SendNotificationToDeviceRequestModel
        {
            DeviceToken = "",
            Title = "Order Confirmed",
            Body = "Your TeeLove order is confirmed."
        }).IsSuccess);
        Assert.False(policy.ValidateSendToDevice(new SendNotificationToDeviceRequestModel
        {
            DeviceToken = "invalid token with spaces",
            Title = "Order Confirmed",
            Body = "Your TeeLove order is confirmed."
        }).IsSuccess);
        Assert.False(policy.ValidateSendToDevice(new SendNotificationToDeviceRequestModel
        {
            DeviceToken = "မြန်မာတိုကင်",
            Title = "Order Confirmed",
            Body = "Your TeeLove order is confirmed."
        }).IsSuccess);
        Assert.False(policy.ValidateSendToDevice(new SendNotificationToDeviceRequestModel
        {
            DeviceToken = "fcm_token_abc123:XYZ-987",
            Title = "",
            Body = "Your TeeLove order is confirmed."
        }).IsSuccess);
        Assert.False(policy.ValidateSendToDevice(new SendNotificationToDeviceRequestModel
        {
            DeviceToken = "fcm_token_abc123:XYZ-987",
            Title = "Order Confirmed",
            Body = "   "
        }).IsSuccess);

        Assert.True(policy.ValidateSendToDevice(new SendNotificationToDeviceRequestModel
        {
            DeviceToken = "fcm_token_abc123:XYZ-987",
            Title = "Order Confirmed",
            Body = "Your TeeLove order is confirmed."
        }).IsSuccess);
    }

    [Fact]
    public void ValidateSendToTopic_AcceptsValidTopicAndRejectsInvalidInputs()
    {
        var policy = new NotificationValidationPolicy();

        Assert.False(policy.ValidateSendToTopic(null).IsSuccess);
        Assert.False(policy.ValidateSendToTopic(new SendNotificationToTopicRequestModel
        {
            Topic = "",
            Title = "New Drops",
            Body = "Check out our latest tees!"
        }).IsSuccess);
        Assert.False(policy.ValidateSendToTopic(new SendNotificationToTopicRequestModel
        {
            Topic = "new drops",
            Title = "New Drops",
            Body = "Check out our latest tees!"
        }).IsSuccess);
        Assert.False(policy.ValidateSendToTopic(new SendNotificationToTopicRequestModel
        {
            Topic = "အသစ်ရောက်",
            Title = "New Drops",
            Body = "Check out our latest tees!"
        }).IsSuccess);
        Assert.False(policy.ValidateSendToTopic(new SendNotificationToTopicRequestModel
        {
            Topic = "promo/sale",
            Title = "New Drops",
            Body = "Check out our latest tees!"
        }).IsSuccess);
        Assert.False(policy.ValidateSendToTopic(new SendNotificationToTopicRequestModel
        {
            Topic = "new_arrivals",
            Title = "",
            Body = "Check out our latest tees!"
        }).IsSuccess);

        Assert.True(policy.ValidateSendToTopic(new SendNotificationToTopicRequestModel
        {
            Topic = "new_arrivals-2026",
            Title = "New Drops",
            Body = "Check out our latest tees!"
        }).IsSuccess);
    }

    [Fact]
    public void ValidateSendToUser_AcceptsValidUserIdAndRejectsInvalidInputs()
    {
        var policy = new NotificationValidationPolicy();

        Assert.False(policy.ValidateSendToUser(null).IsSuccess);
        Assert.False(policy.ValidateSendToUser(new SendNotificationToUserRequestModel
        {
            UserId = 0,
            Title = "Order Update",
            Body = "Your order has shipped."
        }).IsSuccess);
        Assert.False(policy.ValidateSendToUser(new SendNotificationToUserRequestModel
        {
            UserId = 5,
            Title = "",
            Body = "Your order has shipped."
        }).IsSuccess);

        Assert.True(policy.ValidateSendToUser(new SendNotificationToUserRequestModel
        {
            UserId = 5,
            Title = "Order Update",
            Body = "Your order has shipped."
        }).IsSuccess);
    }
}
