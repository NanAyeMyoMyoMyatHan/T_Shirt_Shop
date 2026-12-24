using FirebaseAdmin;
using FirebaseAdmin.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Customer_Model.Features.Notifications;
using T_Shirt_Shop_Database.AppDbContextModels;
using T_Shirt_Shop_Shared;

namespace Customer_Domain.Features.Customer.Notifications;

public interface ICustomerNotificationService
{
    Task<Result<SubscribeNotificationTopicResponseModel>> SubscribeToTopicAsync(
        int userId,
        SubscribeNotificationTopicRequestModel request,
        CancellationToken cancellationToken = default);
}

public sealed class CustomerNotificationService : ICustomerNotificationService
{
    private readonly AppDbContext _database;
    private readonly CustomerNotificationValidationPolicy _validationPolicy;
    private readonly ILogger<CustomerNotificationService> _logger;

    public CustomerNotificationService(
        AppDbContext database,
        CustomerNotificationValidationPolicy validationPolicy,
        ILogger<CustomerNotificationService> logger)
    {
        _database = database;
        _validationPolicy = validationPolicy;
        _logger = logger;
    }

    public async Task<Result<SubscribeNotificationTopicResponseModel>> SubscribeToTopicAsync(
        int userId,
        SubscribeNotificationTopicRequestModel request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (userId <= 0)
            {
                return Result<SubscribeNotificationTopicResponseModel>.UnauthorizedError("Please sign in to enable notifications.");
            }

            var topic = request?.Topic?.Trim() ?? string.Empty;

            _logger.LogInformation(
                "[Customer_Domain] SubscribeToTopicAsync => Registering customer device token. UserId={UserId}, Topic={Topic}",
                userId,
                topic);

            var validationResult = _validationPolicy.ValidateSubscribeTopic(request);
            if (!validationResult.IsSuccess)
            {
                _logger.LogWarning(
                    "[Customer_Domain] SubscribeToTopicAsync => Subscription validation failed. UserId={UserId}, Topic={Topic}, Message={Message}",
                    userId,
                    topic,
                    validationResult.Message);
                return Result<SubscribeNotificationTopicResponseModel>.ValidationError(validationResult.Message);
            }

            var cleanToken = request!.DeviceToken.Trim();
            var nowUtc = DateTime.UtcNow;

            var existingToken = await _database.TblUserDeviceTokens
                .FirstOrDefaultAsync(t => t.DeviceToken == cleanToken, cancellationToken);

            if (existingToken is null)
            {
                _database.TblUserDeviceTokens.Add(new TblUserDeviceToken
                {
                    UserId = userId,
                    DeviceToken = cleanToken,
                    DeviceType = "Web",
                    IsActive = true,
                    CreatedAt = nowUtc,
                    UpdatedAt = nowUtc
                });
            }
            else
            {
                existingToken.UserId = userId;
                existingToken.DeviceType = "Web";
                existingToken.IsActive = true;
                existingToken.UpdatedAt = nowUtc;
            }

            await _database.SaveChangesAsync(cancellationToken);

            if (FirebaseApp.DefaultInstance is null)
            {
                _logger.LogWarning("[Customer_Domain] SubscribeToTopicAsync => FirebaseApp is not initialized.");
                return Result<SubscribeNotificationTopicResponseModel>.SystemError(
                    "Push notifications are not configured right now.");
            }

            var response = await FirebaseMessaging.DefaultInstance.SubscribeToTopicAsync(
                new List<string> { cleanToken },
                topic);

            if (response.FailureCount > 0)
            {
                var reason = response.Errors.FirstOrDefault()?.Reason ?? "unknown";
                _logger.LogWarning(
                    "[Customer_Domain] SubscribeToTopicAsync => Firebase topic subscription failed. UserId={UserId}, Topic={Topic}, Reason={Reason}",
                    userId,
                    topic,
                    reason);
                return Result<SubscribeNotificationTopicResponseModel>.Error(
                    "Could not enable notifications for this browser. Please try again.");
            }

            _logger.LogInformation(
                "[Customer_Domain] SubscribeToTopicAsync => Saved device token and subscribed to topic. UserId={UserId}, Topic={Topic}",
                userId,
                topic);

            return Result<SubscribeNotificationTopicResponseModel>.Success(
                new SubscribeNotificationTopicResponseModel
                {
                    Topic = topic,
                    IsSubscribed = true
                },
                "Notifications enabled successfully.");
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "[Customer_Domain] SubscribeToTopicAsync => Failed registering device token. UserId={UserId}",
                userId);
            return Result<SubscribeNotificationTopicResponseModel>.SystemError(
                "Could not enable notifications right now. Please try again.");
        }
    }
}
