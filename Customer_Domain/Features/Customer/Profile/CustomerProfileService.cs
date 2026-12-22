using System.Net.Http.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Customer_Model.Features.Profile;
using T_Shirt_Shop_Database.AppDbContextModels;
using T_Shirt_Shop_Shared;

namespace Customer_Domain.Features.Customer.Profile;

public interface ICustomerProfileService
{
    Task<Result<GetCustomerAddressesResponseModel>> GetAddressesAsync(
        int userId,
        CancellationToken cancellationToken = default);

    Task<Result<SaveCustomerAddressResponseModel>> SaveAddressAsync(
        int userId,
        SaveCustomerAddressRequestModel request,
        CancellationToken cancellationToken = default);

    Task<Result<DeleteCustomerAddressResponseModel>> DeleteAddressAsync(
        int userId,
        int addressId,
        CancellationToken cancellationToken = default);

    Task<Result<GetCustomerLoyaltyResponseModel>> GetLoyaltyAsync(
        int userId,
        CancellationToken cancellationToken = default);

    Task<Result<GetCustomerRewardsResponseModel>> GetRewardsAsync(
        int userId,
        CancellationToken cancellationToken = default);

    Task<Result<ClaimCustomerRewardResponseModel>> ClaimRewardAsync(
        int userId,
        ClaimCustomerRewardRequestModel request,
        CancellationToken cancellationToken = default);

    Task<Result<SubmitContactFeedbackResponseModel>> SubmitContactFeedbackAsync(
        int? userId,
        SubmitContactFeedbackRequestModel request,
        CancellationToken cancellationToken = default);
}

public sealed partial class CustomerProfileService : ICustomerProfileService
{
    [GeneratedRegex(@"^[A-Za-z\s.'-]+$")]
    private static partial Regex AllowedNamePattern();

    [GeneratedRegex(@"^[0-9]+$")]
    private static partial Regex DigitsOnlyPattern();

    public const string LoyaltyHttpClientName = "CustomerLoyaltyApi";
    private const string LoyaltyEnabledSettingKey = "Loyalty:IsEnabled";

    private readonly AppDbContext _database;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly CustomerLoyaltyOptions _loyaltyOptions;
    private readonly ILogger<CustomerProfileService> _logger;

    public CustomerProfileService(
        AppDbContext database,
        IHttpClientFactory httpClientFactory,
        IOptions<CustomerLoyaltyOptions> loyaltyOptions,
        ILogger<CustomerProfileService> logger)
    {
        _database = database;
        _httpClientFactory = httpClientFactory;
        _loyaltyOptions = loyaltyOptions.Value;
        _logger = logger;
    }

    public async Task<Result<GetCustomerAddressesResponseModel>> GetAddressesAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (userId <= 0)
            {
                return Result<GetCustomerAddressesResponseModel>.UnauthorizedError("Please sign in to view your addresses.");
            }

            var addresses = await _database.TblUserAddresses
                .AsNoTracking()
                .Where(a => a.UserId == userId && !a.IsDeleted)
                .OrderByDescending(a => a.IsDefault)
                .ThenByDescending(a => a.CreatedAt)
                .ToListAsync(cancellationToken);

            return Result<GetCustomerAddressesResponseModel>.Success(
                new GetCustomerAddressesResponseModel
                {
                    Addresses = addresses.Select(MapAddress).ToList()
                },
                "Addresses loaded.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Customer_Domain] GetAddressesAsync => Failed loading addresses for UserId={UserId}", userId);
            return Result<GetCustomerAddressesResponseModel>.SystemError("Unable to load saved addresses.");
        }
    }

    public async Task<Result<SaveCustomerAddressResponseModel>> SaveAddressAsync(
        int userId,
        SaveCustomerAddressRequestModel request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (userId <= 0)
            {
                return Result<SaveCustomerAddressResponseModel>.UnauthorizedError("Please sign in to save an address.");
            }

            if (request is null)
            {
                return Result<SaveCustomerAddressResponseModel>.ValidationError("Address details are required.");
            }

            var recipientName = request.RecipientName?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(recipientName) || !AllowedNamePattern().IsMatch(recipientName))
            {
                return Result<SaveCustomerAddressResponseModel>.ValidationError(
                    "Recipient name is required and must contain English letters only.");
            }

            var phoneNumber = request.PhoneNumber?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(phoneNumber) || !DigitsOnlyPattern().IsMatch(phoneNumber))
            {
                return Result<SaveCustomerAddressResponseModel>.ValidationError(
                    "Phone number is required and must contain digits (0-9) only.");
            }

            if (string.IsNullOrWhiteSpace(request.AddressLine)
                || string.IsNullOrWhiteSpace(request.Township)
                || string.IsNullOrWhiteSpace(request.City))
            {
                return Result<SaveCustomerAddressResponseModel>.ValidationError(
                    "Address line, township, and city are required.");
            }

            if (request.IsDefault)
            {
                var existingDefaults = await _database.TblUserAddresses
                    .Where(a => a.UserId == userId && !a.IsDeleted && a.IsDefault)
                    .ToListAsync(cancellationToken);

                foreach (var item in existingDefaults)
                {
                    item.IsDefault = false;
                }
            }

            TblUserAddress? entity = null;
            if (request.AddressId.HasValue && request.AddressId.Value > 0)
            {
                entity = await _database.TblUserAddresses
                    .FirstOrDefaultAsync(
                        a => a.AddressId == request.AddressId.Value && a.UserId == userId && !a.IsDeleted,
                        cancellationToken);
            }

            var now = DateTime.UtcNow;
            if (entity is null)
            {
                entity = new TblUserAddress
                {
                    UserId = userId,
                    CreatedAt = now,
                    IsDeleted = false
                };
                _database.TblUserAddresses.Add(entity);
            }
            else
            {
                entity.UpdatedAt = now;
            }

            entity.AddressLabel = string.IsNullOrWhiteSpace(request.AddressLabel) ? "Home" : request.AddressLabel.Trim();
            entity.RecipientName = recipientName;
            entity.PhoneNumber = phoneNumber;
            entity.AddressLine = request.AddressLine.Trim();
            entity.Township = request.Township.Trim();
            entity.City = request.City.Trim();
            entity.StateOrRegion = string.IsNullOrWhiteSpace(request.StateOrRegion) ? request.City.Trim() : request.StateOrRegion.Trim();
            entity.PostalCode = string.IsNullOrWhiteSpace(request.PostalCode) ? null : request.PostalCode.Trim();
            entity.IsDefault = request.IsDefault;

            await _database.SaveChangesAsync(cancellationToken);

            return Result<SaveCustomerAddressResponseModel>.Success(
                new SaveCustomerAddressResponseModel { Address = MapAddress(entity) },
                "Address saved.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Customer_Domain] SaveAddressAsync => Failed saving address for UserId={UserId}", userId);
            return Result<SaveCustomerAddressResponseModel>.SystemError("Could not save the address.");
        }
    }

    public async Task<Result<DeleteCustomerAddressResponseModel>> DeleteAddressAsync(
        int userId,
        int addressId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (userId <= 0)
            {
                return Result<DeleteCustomerAddressResponseModel>.UnauthorizedError("Please sign in to delete an address.");
            }

            var address = await _database.TblUserAddresses
                .FirstOrDefaultAsync(
                    a => a.AddressId == addressId && a.UserId == userId && !a.IsDeleted,
                    cancellationToken);

            if (address is null)
            {
                return Result<DeleteCustomerAddressResponseModel>.NotFoundError("Address not found.");
            }

            address.IsDeleted = true;
            address.DeletedAt = DateTime.UtcNow;
            address.DeletedBy = userId;
            await _database.SaveChangesAsync(cancellationToken);

            return Result<DeleteCustomerAddressResponseModel>.Success(
                new DeleteCustomerAddressResponseModel { IsDeleted = true },
                "Address removed.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Customer_Domain] DeleteAddressAsync => Failed deleting address {AddressId}", addressId);
            return Result<DeleteCustomerAddressResponseModel>.SystemError("Could not remove the address.");
        }
    }

    public async Task<Result<GetCustomerLoyaltyResponseModel>> GetLoyaltyAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (userId <= 0)
            {
                return Result<GetCustomerLoyaltyResponseModel>.UnauthorizedError("Please sign in to view loyalty points.");
            }

            var setting = await _database.TblSystemSettings
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.SettingKey == LoyaltyEnabledSettingKey, cancellationToken);

            var isEnabled = setting is null
                || (bool.TryParse(setting.SettingValue, out var parsed) && parsed);

            if (!isEnabled)
            {
                return Result<GetCustomerLoyaltyResponseModel>.Success(
                    new GetCustomerLoyaltyResponseModel
                    {
                        IsEnabled = false
                    },
                    "Loyalty point system is currently disabled.");
            }

            var loyalty = await _database.TblCustomerLoyaltyPoints
                .AsNoTracking()
                .FirstOrDefaultAsync(l => l.UserId == userId, cancellationToken);

            if (loyalty is null)
            {
                return Result<GetCustomerLoyaltyResponseModel>.Success(
                    new GetCustomerLoyaltyResponseModel
                    {
                        IsEnabled = true,
                        CurrentBalance = 0m,
                        LifetimePoints = 0m,
                        RedeemedPoints = 0m,
                        TierName = "Warm Member"
                    },
                    "Loyalty summary loaded.");
            }

            var redeemed = Math.Max(0m, loyalty.LifetimePoints - loyalty.CurrentBalance);
            var tierName = loyalty.LifetimePoints switch
            {
                >= 5000m => "Velvet Cocoa VIP",
                >= 1500m => "Caramel Club",
                _ => "Warm Member"
            };

            return Result<GetCustomerLoyaltyResponseModel>.Success(
                new GetCustomerLoyaltyResponseModel
                {
                    IsEnabled = true,
                    CurrentBalance = loyalty.CurrentBalance,
                    LifetimePoints = loyalty.LifetimePoints,
                    RedeemedPoints = redeemed,
                    TierName = tierName,
                    LastSyncedAt = loyalty.LastSyncedAt
                },
                "Loyalty summary loaded.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Customer_Domain] GetLoyaltyAsync => Failed loading loyalty for UserId={UserId}", userId);
            return Result<GetCustomerLoyaltyResponseModel>.SystemError("Unable to load loyalty points right now.");
        }
    }

    public async Task<Result<GetCustomerRewardsResponseModel>> GetRewardsAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (userId <= 0)
            {
                return Result<GetCustomerRewardsResponseModel>.UnauthorizedError("Please sign in to view rewards.");
            }

            if (!await IsLoyaltyEnabledAsync(cancellationToken))
            {
                return Result<GetCustomerRewardsResponseModel>.Success(
                    new GetCustomerRewardsResponseModel { IsEnabled = false },
                    "Loyalty point system is currently disabled.");
            }

            var loyalty = await _database.TblCustomerLoyaltyPoints
                .AsNoTracking()
                .FirstOrDefaultAsync(l => l.UserId == userId, cancellationToken);

            var apiResult = await SendLoyaltyRequestAsync<object, List<ExternalRewardItem>>(
                HttpMethod.Get,
                "api/v1/rewards/active",
                body: null,
                nameof(GetRewardsAsync),
                cancellationToken);

            if (!apiResult.IsSuccess)
            {
                return Result<GetCustomerRewardsResponseModel>.SystemError(apiResult.Message);
            }

            var rewards = (apiResult.Data ?? new List<ExternalRewardItem>())
                .Where(r => r.IsActive)
                .Select(r => new CustomerRewardItemModel
                {
                    Id = r.Id,
                    Name = r.Name,
                    Description = r.Description,
                    PointCost = r.PointCost,
                    StockQuantity = r.StockQuantity,
                    IsActive = r.IsActive
                })
                .ToList();

            return Result<GetCustomerRewardsResponseModel>.Success(
                new GetCustomerRewardsResponseModel
                {
                    IsEnabled = true,
                    CurrentBalance = loyalty?.CurrentBalance ?? 0m,
                    Rewards = rewards
                },
                "Active rewards loaded.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Customer_Domain] GetRewardsAsync => Failed loading rewards for UserId={UserId}", userId);
            return Result<GetCustomerRewardsResponseModel>.SystemError("Unable to load rewards right now.");
        }
    }

    public async Task<Result<ClaimCustomerRewardResponseModel>> ClaimRewardAsync(
        int userId,
        ClaimCustomerRewardRequestModel request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (userId <= 0)
            {
                return Result<ClaimCustomerRewardResponseModel>.UnauthorizedError("Please sign in to claim rewards.");
            }

            if (request is null || string.IsNullOrWhiteSpace(request.RewardId))
            {
                return Result<ClaimCustomerRewardResponseModel>.ValidationError("Please select a reward to claim.");
            }

            if (!await IsLoyaltyEnabledAsync(cancellationToken))
            {
                return Result<ClaimCustomerRewardResponseModel>.ValidationError("Loyalty point system is currently disabled.");
            }

            var payload = new ExternalClaimRewardRequest
            {
                ExternalUserId = userId.ToString(),
                RewardId = request.RewardId.Trim(),
                ReferenceId = $"claim-{userId}-{DateTime.UtcNow:yyyyMMddHHmmss}"
            };

            var claimResult = await SendLoyaltyRequestAsync<ExternalClaimRewardRequest, ExternalClaimRewardResponse>(
                HttpMethod.Post,
                "api/v1/redemption/claim",
                payload,
                nameof(ClaimRewardAsync),
                cancellationToken);

            if (!claimResult.IsSuccess || claimResult.Data is null || !claimResult.Data.Success)
            {
                return Result<ClaimCustomerRewardResponseModel>.ValidationError(
                    string.IsNullOrWhiteSpace(claimResult.Message)
                        ? "Unable to claim this reward right now."
                        : claimResult.Message);
            }

            var lookupResult = await SendLoyaltyRequestAsync<object, ExternalLookupBalanceResponse>(
                HttpMethod.Get,
                $"api/v1/accounts/lookup/{Uri.EscapeDataString(userId.ToString())}",
                body: null,
                nameof(ClaimRewardAsync),
                cancellationToken);

            decimal updatedBalance = 0m;
            decimal lifetimePoints = 0m;
            if (lookupResult.IsSuccess && lookupResult.Data is not null)
            {
                updatedBalance = lookupResult.Data.CurrentBalance;
                lifetimePoints = lookupResult.Data.LifetimePoints;
                await UpsertLocalBalanceAsync(
                    userId,
                    lookupResult.Data.AccountId,
                    updatedBalance,
                    lifetimePoints,
                    cancellationToken);
            }

            _logger.LogInformation(
                "[Customer_Domain] ClaimRewardAsync => Reward claimed. UserId={UserId}, RewardId={RewardId}, UpdatedBalance={UpdatedBalance}",
                userId,
                request.RewardId,
                updatedBalance);

            return Result<ClaimCustomerRewardResponseModel>.Success(
                new ClaimCustomerRewardResponseModel
                {
                    RewardId = request.RewardId.Trim(),
                    UpdatedBalance = updatedBalance,
                    LifetimePoints = lifetimePoints
                },
                string.IsNullOrWhiteSpace(claimResult.Data.Message)
                    ? "Reward claimed successfully!"
                    : claimResult.Data.Message);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Customer_Domain] ClaimRewardAsync => Failed claiming reward for UserId={UserId}", userId);
            return Result<ClaimCustomerRewardResponseModel>.SystemError("Unable to claim reward right now.");
        }
    }

    public async Task<Result<SubmitContactFeedbackResponseModel>> SubmitContactFeedbackAsync(
        int? userId,
        SubmitContactFeedbackRequestModel request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (request is null)
            {
                return Result<SubmitContactFeedbackResponseModel>.ValidationError("Message details are required.");
            }

            var fullName = request.FullName?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(fullName) || !AllowedNamePattern().IsMatch(fullName))
            {
                return Result<SubmitContactFeedbackResponseModel>.ValidationError(
                    "Full name is required and must contain English letters only.");
            }

            var email = request.Email?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(email) || !email.Contains('@') || email.Contains(' '))
            {
                return Result<SubmitContactFeedbackResponseModel>.ValidationError(
                    "Please enter a valid email address.");
            }

            var subject = request.Subject?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(subject))
            {
                return Result<SubmitContactFeedbackResponseModel>.ValidationError("Subject is required.");
            }

            var message = request.Message?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(message))
            {
                return Result<SubmitContactFeedbackResponseModel>.ValidationError("Message is required.");
            }

            var entity = new TblContactFeedback
            {
                UserId = userId.HasValue && userId.Value > 0 ? userId.Value : null,
                FullName = fullName,
                Email = email,
                Subject = subject,
                Message = message,
                Status = "New",
                CreatedAt = DateTime.UtcNow
            };

            _database.TblContactFeedbacks.Add(entity);
            await _database.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "[Customer_Domain] SubmitContactFeedbackAsync => Feedback submitted. FeedbackId={FeedbackId}, Email={Email}",
                entity.FeedbackId,
                entity.Email);

            return Result<SubmitContactFeedbackResponseModel>.Success(
                new SubmitContactFeedbackResponseModel
                {
                    FeedbackId = entity.FeedbackId,
                    FullName = entity.FullName
                },
                "Your message has been sent. Thank you!");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Customer_Domain] SubmitContactFeedbackAsync => Failed saving contact feedback.");
            return Result<SubmitContactFeedbackResponseModel>.SystemError("Unable to send your message right now.");
        }
    }

    private async Task<bool> IsLoyaltyEnabledAsync(CancellationToken cancellationToken)
    {
        if (!_loyaltyOptions.Enabled)
        {
            return false;
        }

        var setting = await _database.TblSystemSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.SettingKey == LoyaltyEnabledSettingKey, cancellationToken);

        return setting is null
            || (bool.TryParse(setting.SettingValue, out var parsed) && parsed);
    }

    private async Task UpsertLocalBalanceAsync(
        int userId,
        string? accountId,
        decimal currentBalance,
        decimal lifetimePoints,
        CancellationToken cancellationToken)
    {
        var nowUtc = DateTime.UtcNow;
        var entity = await _database.TblCustomerLoyaltyPoints
            .FirstOrDefaultAsync(l => l.UserId == userId, cancellationToken);

        if (entity is null)
        {
            entity = new TblCustomerLoyaltyPoint
            {
                UserId = userId,
                AccountId = accountId,
                CurrentBalance = currentBalance,
                LifetimePoints = lifetimePoints,
                LastSyncedAt = nowUtc,
                UpdatedAt = nowUtc
            };
            _database.TblCustomerLoyaltyPoints.Add(entity);
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(accountId))
            {
                entity.AccountId = accountId;
            }

            entity.CurrentBalance = currentBalance;
            entity.LifetimePoints = lifetimePoints;
            entity.LastSyncedAt = nowUtc;
            entity.UpdatedAt = nowUtc;
        }

        await _database.SaveChangesAsync(cancellationToken);
    }

    private async Task<Result<TResponse>> SendLoyaltyRequestAsync<TRequest, TResponse>(
        HttpMethod method,
        string relativePath,
        TRequest? body,
        string callerMethod,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_loyaltyOptions.BaseUrl)
            || string.IsNullOrWhiteSpace(_loyaltyOptions.SystemId)
            || string.IsNullOrWhiteSpace(_loyaltyOptions.ApiKey))
        {
            return Result<TResponse>.SystemError("Loyalty API configuration is missing.");
        }

        var client = _httpClientFactory.CreateClient(LoyaltyHttpClientName);
        using var requestMessage = new HttpRequestMessage(method, relativePath);
        if (body is not null)
        {
            requestMessage.Content = JsonContent.Create(body);
        }

        using var response = await client.SendAsync(requestMessage, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning(
                "[Customer_Domain] {CallerMethod} => Loyalty API returned error. Path={Path}, StatusCode={StatusCode}",
                callerMethod,
                relativePath,
                (int)response.StatusCode);

            var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
            return Result<TResponse>.ValidationError(
                string.IsNullOrWhiteSpace(errorContent)
                    ? "Could not complete loyalty request."
                    : errorContent);
        }

        var data = await response.Content.ReadFromJsonAsync<TResponse>(cancellationToken: cancellationToken);
        if (data is null)
        {
            return Result<TResponse>.SystemError("Loyalty API returned an empty response.");
        }

        return Result<TResponse>.Success(data);
    }

    private sealed class ExternalRewardItem
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("pointCost")]
        public decimal PointCost { get; set; }

        [JsonPropertyName("stockQuantity")]
        public int StockQuantity { get; set; }

        [JsonPropertyName("isActive")]
        public bool IsActive { get; set; }
    }

    private sealed class ExternalClaimRewardRequest
    {
        [JsonPropertyName("externalUserId")]
        public string ExternalUserId { get; set; } = string.Empty;

        [JsonPropertyName("rewardId")]
        public string RewardId { get; set; } = string.Empty;

        [JsonPropertyName("referenceId")]
        public string ReferenceId { get; set; } = string.Empty;
    }

    private sealed class ExternalClaimRewardResponse
    {
        [JsonPropertyName("success")]
        public bool Success { get; set; }

        [JsonPropertyName("message")]
        public string? Message { get; set; }
    }

    private sealed class ExternalLookupBalanceResponse
    {
        [JsonPropertyName("accountId")]
        public string AccountId { get; set; } = string.Empty;

        [JsonPropertyName("currentBalance")]
        public decimal CurrentBalance { get; set; }

        [JsonPropertyName("lifetimePoints")]
        public decimal LifetimePoints { get; set; }
    }

    private static CustomerAddressModel MapAddress(TblUserAddress entity) => new()
    {
        AddressId = entity.AddressId,
        AddressLabel = entity.AddressLabel,
        RecipientName = entity.RecipientName,
        PhoneNumber = entity.PhoneNumber,
        AddressLine = entity.AddressLine,
        Township = entity.Township,
        City = entity.City,
        StateOrRegion = entity.StateOrRegion,
        PostalCode = entity.PostalCode,
        IsDefault = entity.IsDefault
    };
}
