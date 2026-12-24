using FirebaseAdmin;
using FirebaseAdmin.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Admin_Model.Features.Notifications;
using T_Shirt_Shop_Database.AppDbContextModels;
using T_Shirt_Shop_Shared;

namespace Admin_Domain.Features.Admin.Notification;

public interface IFirebaseNotificationService
{
    Task<Result<GetNotificationCustomersResponseModel>> GetTargetCustomersAsync(
        CancellationToken cancellationToken = default);

    Task<Result<SendNotificationToDeviceResponseModel>> SendToDeviceAsync(
        SendNotificationToDeviceRequestModel request,
        CancellationToken cancellationToken = default);

    Task<Result<SendNotificationToTopicResponseModel>> SendToTopicAsync(
        SendNotificationToTopicRequestModel request,
        CancellationToken cancellationToken = default);

    Task<Result<SendNotificationToUserResponseModel>> SendToUserAsync(
        SendNotificationToUserRequestModel request,
        CancellationToken cancellationToken = default);
}

public sealed class FirebaseNotificationService : IFirebaseNotificationService
{
    private readonly AppDbContext _database;
    private readonly NotificationValidationPolicy _validationPolicy;
    private readonly ILogger<FirebaseNotificationService> _logger;

    public FirebaseNotificationService(
        AppDbContext database,
        NotificationValidationPolicy validationPolicy,
        ILogger<FirebaseNotificationService> logger)
    {
        _database = database;
        _validationPolicy = validationPolicy;
        _logger = logger;
    }

    public async Task<Result<GetNotificationCustomersResponseModel>> GetTargetCustomersAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("[Admin_Domain] GetTargetCustomersAsync => Loading customers with active push tokens.");

            var customers = await _database.Database
                .SqlQuery<NotificationTargetCustomerModel>($"EXEC dbo.sp_GetNotificationTargetCustomers")
                .ToListAsync(cancellationToken);

            _logger.LogInformation(
                "[Admin_Domain] GetTargetCustomersAsync => Loaded notification target customers. Count={Count}",
                customers.Count);

            return Result<GetNotificationCustomersResponseModel>.Success(
                new GetNotificationCustomersResponseModel
                {
                    Customers = customers
                },
                "Registered notification customers loaded.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Admin_Domain] GetTargetCustomersAsync => Failed loading notification customers.");
            return Result<GetNotificationCustomersResponseModel>.SystemError(
                "Unable to load customers right now. Please try again.");
        }
    }

    public async Task<Result<SendNotificationToDeviceResponseModel>> SendToDeviceAsync(
        SendNotificationToDeviceRequestModel request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("[Admin_Domain] SendToDeviceAsync => Sending push notification to device.");

            var validationResult = _validationPolicy.ValidateSendToDevice(request);
            if (!validationResult.IsSuccess)
            {
                _logger.LogWarning(
                    "[Admin_Domain] SendToDeviceAsync => Request validation failed. Message={Message}",
                    validationResult.Message);
                return Result<SendNotificationToDeviceResponseModel>.ValidationError(validationResult.Message);
            }

            if (FirebaseApp.DefaultInstance is null)
            {
                _logger.LogWarning("[Admin_Domain] SendToDeviceAsync => FirebaseApp is not initialized.");
                return Result<SendNotificationToDeviceResponseModel>.SystemError(
                    "Notification service is not configured right now.");
            }

            // FCM client registration tokens must be sent via Message.Token (Message.Fid expects a Firebase Installation ID).
#pragma warning disable CS0618
            var message = new Message
            {
                Token = request.DeviceToken.Trim(),
                Notification = new FirebaseAdmin.Messaging.Notification
                {
                    Title = request.Title.Trim(),
                    Body = request.Body.Trim()
                },
                Data = BuildDataPayload(request.Data)
            };
#pragma warning restore CS0618

            var messageId = await FirebaseMessaging.DefaultInstance.SendAsync(message, cancellationToken);

            _logger.LogInformation(
                "[Admin_Domain] SendToDeviceAsync => Push notification sent successfully. MessageId={MessageId}",
                messageId);

            return Result<SendNotificationToDeviceResponseModel>.Success(
                new SendNotificationToDeviceResponseModel
                {
                    MessageId = messageId
                },
                "Notification sent successfully.");
        }
        catch (FirebaseMessagingException exception)
        {
            _logger.LogWarning(
                exception,
                "[Admin_Domain] SendToDeviceAsync => Firebase rejected device notification. ErrorCode={ErrorCode}",
                exception.MessagingErrorCode);

            if (exception.MessagingErrorCode is MessagingErrorCode.Unregistered or MessagingErrorCode.InvalidArgument)
            {
                return Result<SendNotificationToDeviceResponseModel>.ValidationError(
                    "The target device token is invalid or no longer registered.");
            }

            return Result<SendNotificationToDeviceResponseModel>.Error(
                "Unable to send notification right now. Please try again.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Admin_Domain] SendToDeviceAsync => Failed sending push notification to device.");
            return Result<SendNotificationToDeviceResponseModel>.SystemError(
                "Unable to send notification right now. Please try again.");
        }
    }

    public async Task<Result<SendNotificationToTopicResponseModel>> SendToTopicAsync(
        SendNotificationToTopicRequestModel request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var topic = request?.Topic?.Trim() ?? string.Empty;

            _logger.LogInformation(
                "[Admin_Domain] SendToTopicAsync => Sending push notification to topic. Topic={Topic}",
                topic);

            var validationResult = _validationPolicy.ValidateSendToTopic(request);
            if (!validationResult.IsSuccess)
            {
                _logger.LogWarning(
                    "[Admin_Domain] SendToTopicAsync => Request validation failed. Topic={Topic}, Message={Message}",
                    topic,
                    validationResult.Message);
                return Result<SendNotificationToTopicResponseModel>.ValidationError(validationResult.Message);
            }

            if (FirebaseApp.DefaultInstance is null)
            {
                _logger.LogWarning("[Admin_Domain] SendToTopicAsync => FirebaseApp is not initialized.");
                return Result<SendNotificationToTopicResponseModel>.SystemError(
                    "Notification service is not configured right now.");
            }

            var message = new Message
            {
                Topic = topic,
                Notification = new FirebaseAdmin.Messaging.Notification
                {
                    Title = request!.Title.Trim(),
                    Body = request.Body.Trim()
                },
                Data = BuildDataPayload(request.Data)
            };

            var messageId = await FirebaseMessaging.DefaultInstance.SendAsync(message, cancellationToken);

            _logger.LogInformation(
                "[Admin_Domain] SendToTopicAsync => Topic push notification sent successfully. Topic={Topic}, MessageId={MessageId}",
                topic,
                messageId);

            return Result<SendNotificationToTopicResponseModel>.Success(
                new SendNotificationToTopicResponseModel
                {
                    MessageId = messageId,
                    Topic = topic
                },
                "Notification sent successfully.");
        }
        catch (FirebaseMessagingException exception)
        {
            _logger.LogWarning(
                exception,
                "[Admin_Domain] SendToTopicAsync => Firebase rejected topic notification. ErrorCode={ErrorCode}",
                exception.MessagingErrorCode);

            return Result<SendNotificationToTopicResponseModel>.Error(
                "Unable to send notification right now. Please try again.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Admin_Domain] SendToTopicAsync => Failed sending push notification to topic.");
            return Result<SendNotificationToTopicResponseModel>.SystemError(
                "Unable to send notification right now. Please try again.");
        }
    }

    public async Task<Result<SendNotificationToUserResponseModel>> SendToUserAsync(
        SendNotificationToUserRequestModel request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var userId = request?.UserId ?? 0;
            _logger.LogInformation(
                "[Admin_Domain] SendToUserAsync => Sending push notification to customer devices. UserId={UserId}",
                userId);

            var validationResult = _validationPolicy.ValidateSendToUser(request);
            if (!validationResult.IsSuccess)
            {
                _logger.LogWarning(
                    "[Admin_Domain] SendToUserAsync => Request validation failed. UserId={UserId}, Message={Message}",
                    userId,
                    validationResult.Message);
                return Result<SendNotificationToUserResponseModel>.ValidationError(validationResult.Message);
            }

            var tokenEntities = await _database.TblUserDeviceTokens
                .Where(t => t.UserId == userId && t.IsActive)
                .ToListAsync(cancellationToken);

            if (tokenEntities.Count == 0)
            {
                _logger.LogInformation(
                    "[Admin_Domain] SendToUserAsync => Customer has no active device tokens. UserId={UserId}",
                    userId);
                return Result<SendNotificationToUserResponseModel>.NotFoundError(
                    "This customer has not enabled push notifications on any device yet.");
            }

            if (FirebaseApp.DefaultInstance is null)
            {
                _logger.LogWarning("[Admin_Domain] SendToUserAsync => FirebaseApp is not initialized.");
                return Result<SendNotificationToUserResponseModel>.SystemError(
                    "Notification service is not configured right now.");
            }

#pragma warning disable CS0618
            var multicastMessage = new MulticastMessage
            {
                Tokens = tokenEntities.Select(t => t.DeviceToken).ToList(),
                Notification = new FirebaseAdmin.Messaging.Notification
                {
                    Title = request!.Title.Trim(),
                    Body = request.Body.Trim()
                },
                Data = BuildDataPayload(request.Data)
            };
#pragma warning restore CS0618

            var batchResponse = await FirebaseMessaging.DefaultInstance.SendEachForMulticastAsync(
                multicastMessage,
                cancellationToken);

            var deactivatedAny = false;
            var nowUtc = DateTime.UtcNow;
            for (var index = 0; index < batchResponse.Responses.Count && index < tokenEntities.Count; index++)
            {
                var itemResponse = batchResponse.Responses[index];
                if (!itemResponse.IsSuccess
                    && itemResponse.Exception?.MessagingErrorCode is MessagingErrorCode.Unregistered or MessagingErrorCode.InvalidArgument)
                {
                    tokenEntities[index].IsActive = false;
                    tokenEntities[index].UpdatedAt = nowUtc;
                    deactivatedAny = true;
                }
            }

            if (deactivatedAny)
            {
                await _database.SaveChangesAsync(cancellationToken);
            }

            _logger.LogInformation(
                "[Admin_Domain] SendToUserAsync => Completed customer push notification. UserId={UserId}, SentCount={SentCount}, FailedCount={FailedCount}",
                userId,
                batchResponse.SuccessCount,
                batchResponse.FailureCount);

            if (batchResponse.SuccessCount == 0)
            {
                return Result<SendNotificationToUserResponseModel>.Error(
                    "Could not deliver notification to the customer's registered device(s).");
            }

            return Result<SendNotificationToUserResponseModel>.Success(
                new SendNotificationToUserResponseModel
                {
                    UserId = userId,
                    SentCount = batchResponse.SuccessCount,
                    FailedCount = batchResponse.FailureCount
                },
                $"Notification sent to {batchResponse.SuccessCount} device(s).");
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "[Admin_Domain] SendToUserAsync => Failed sending push notification to customer. UserId={UserId}",
                request?.UserId ?? 0);
            return Result<SendNotificationToUserResponseModel>.SystemError(
                "Unable to send notification right now. Please try again.");
        }
    }

    private static IReadOnlyDictionary<string, string>? BuildDataPayload(Dictionary<string, string>? data)
    {
        if (data is null || data.Count == 0)
        {
            return null;
        }

        var cleaned = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var entry in data)
        {
            if (!string.IsNullOrWhiteSpace(entry.Key) && entry.Value is not null)
            {
                cleaned[entry.Key.Trim()] = entry.Value;
            }
        }

        return cleaned.Count > 0 ? cleaned : null;
    }
}
