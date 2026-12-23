using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Admin_Model.Features.Loyalty;
using T_Shirt_Shop_Database.AppDbContextModels;
using T_Shirt_Shop_Shared;

namespace Admin_Domain.Features.Admin.Loyalty;

public interface ILoyaltyPointService
{
    Task<bool> IsLoyaltyEnabledAsync(CancellationToken cancellationToken = default);
    string? ResolveEventKey(bool isFirstPurchase, decimal orderAmount);
    Task<Result<LoyaltySettingsResponseModel>> GetSettingsAsync(CancellationToken cancellationToken = default);
    Task<Result<UpdateLoyaltyStatusResponseModel>> UpdateSystemStatusAsync(UpdateLoyaltyStatusRequestModel request, int actingUserId = 0, CancellationToken cancellationToken = default);
    Task<Result<GetCustomerLoyaltyPointsResponseModel>> GetCustomerPointsPagedListAsync(GetCustomerLoyaltyPointsRequestModel request, CancellationToken cancellationToken = default);
    Task<Result<AwardLoyaltyPointsResponseModel>> AwardPointsAsync(AwardLoyaltyPointsRequestModel request, CancellationToken cancellationToken = default);
    Task<Result<LookupCustomerBalanceResponseModel>> LookupBalanceAsync(LookupCustomerBalanceRequestModel request, CancellationToken cancellationToken = default);
    Task<Result<GetActiveRewardsResponseModel>> GetActiveRewardsAsync(CancellationToken cancellationToken = default);
    Task<Result<ClaimLoyaltyRewardResponseModel>> ClaimRewardAsync(ClaimLoyaltyRewardRequestModel request, CancellationToken cancellationToken = default);
}

public sealed class LoyaltyPointService : ILoyaltyPointService
{
    public const string HttpClientName = "LoyaltyApi";
    private const string LoyaltyEnabledSettingKey = "Loyalty:IsEnabled";

    private readonly AppDbContext _database;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly LoyaltyOptions _options;
    private readonly ILogger<LoyaltyPointService> _logger;

    public LoyaltyPointService(
        AppDbContext database,
        IHttpClientFactory httpClientFactory,
        IOptions<LoyaltyOptions> options,
        ILogger<LoyaltyPointService> logger)
    {
        _database = database;
        _httpClientFactory = httpClientFactory;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<bool> IsLoyaltyEnabledAsync(CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
        {
            return false;
        }

        var setting = await _database.TblSystemSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.SettingKey == LoyaltyEnabledSettingKey, cancellationToken);

        if (setting is null)
        {
            return true;
        }

        return bool.TryParse(setting.SettingValue, out var isEnabled) && isEnabled;
    }

    public string? ResolveEventKey(bool isFirstPurchase, decimal orderAmount)
    {
        if (isFirstPurchase)
        {
            if (!string.IsNullOrWhiteSpace(_options.FirstTimeEventKey))
            {
                return _options.FirstTimeEventKey.Trim();
            }

            return string.IsNullOrWhiteSpace(_options.EventKey) ? null : _options.EventKey.Trim();
        }

        if (orderAmount <= _options.OrderCompletedMinimumAmount)
        {
            return null;
        }

        return string.IsNullOrWhiteSpace(_options.EventKey) ? null : _options.EventKey.Trim();
    }

    public async Task<Result<LoyaltySettingsResponseModel>> GetSettingsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var setting = await _database.TblSystemSettings
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.SettingKey == LoyaltyEnabledSettingKey, cancellationToken);

            var dbEnabled = setting is null
                || (bool.TryParse(setting.SettingValue, out var parsed) && parsed);

            return Result<LoyaltySettingsResponseModel>.Success(new LoyaltySettingsResponseModel
            {
                IsEnabled = _options.Enabled && dbEnabled,
                ConfigEnabled = _options.Enabled,
                DatabaseEnabled = dbEnabled,
                EventKey = _options.EventKey,
                UpdatedAt = setting?.UpdatedAt
            });
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Admin_Domain] GetSettingsAsync => Failed loading loyalty settings.");
            return Result<LoyaltySettingsResponseModel>.SystemError("Could not load loyalty settings.");
        }
    }

    public async Task<Result<UpdateLoyaltyStatusResponseModel>> UpdateSystemStatusAsync(
        UpdateLoyaltyStatusRequestModel request,
        int actingUserId = 0,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var nowUtc = DateTime.UtcNow;
            var setting = await _database.TblSystemSettings
                .FirstOrDefaultAsync(s => s.SettingKey == LoyaltyEnabledSettingKey, cancellationToken);

            if (setting is null)
            {
                setting = new TblSystemSetting
                {
                    SettingKey = LoyaltyEnabledSettingKey,
                    SettingValue = request.IsEnabled ? "true" : "false",
                    Description = "Controls whether the third-party loyalty point system is enabled.",
                    UpdatedAt = nowUtc,
                    UpdatedBy = actingUserId > 0 ? actingUserId : null
                };
                _database.TblSystemSettings.Add(setting);
            }
            else
            {
                setting.SettingValue = request.IsEnabled ? "true" : "false";
                setting.UpdatedAt = nowUtc;
                setting.UpdatedBy = actingUserId > 0 ? actingUserId : null;
            }

            await _database.SaveChangesAsync(cancellationToken);

            var effectiveEnabled = _options.Enabled && request.IsEnabled;

            _logger.LogInformation(
                "[Admin_Domain] UpdateSystemStatusAsync => Loyalty system status updated. Requested={Requested}, Effective={Effective}, ActingUserId={ActingUserId}",
                request.IsEnabled,
                effectiveEnabled,
                actingUserId);

            return Result<UpdateLoyaltyStatusResponseModel>.Success(
                new UpdateLoyaltyStatusResponseModel
                {
                    IsEnabled = effectiveEnabled,
                    ConfigEnabled = _options.Enabled,
                    UpdatedAt = nowUtc
                },
                request.IsEnabled
                    ? "Loyalty system has been enabled."
                    : "Loyalty system has been disabled.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Admin_Domain] UpdateSystemStatusAsync => Failed updating loyalty system status.");
            return Result<UpdateLoyaltyStatusResponseModel>.SystemError("Could not update loyalty system status.");
        }
    }

    public async Task<Result<GetCustomerLoyaltyPointsResponseModel>> GetCustomerPointsPagedListAsync(
        GetCustomerLoyaltyPointsRequestModel request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var pageSizeValidation = request.PageSize.ValidatePageSize();
            if (!pageSizeValidation.IsSuccess)
            {
                return Result<GetCustomerLoyaltyPointsResponseModel>.ValidationError(pageSizeValidation.Message);
            }

            var pageNo = request.PageNo.NormalizePageNo();
            var searchTerm = string.IsNullOrWhiteSpace(request.SearchTerm) ? null : request.SearchTerm.Trim();

            var rows = await _database.Database
                .SqlQuery<CustomerLoyaltyPointRecord>(
                    $"EXEC dbo.sp_GetCustomerLoyaltyPointsPagedList @SearchTerm = {searchTerm}, @PageNo = {pageNo}, @PageSize = {request.PageSize}")
                .ToListAsync(cancellationToken);

            var totalCount = rows.FirstOrDefault()?.TotalCount ?? 0;
            var items = rows.Select(r => new CustomerLoyaltyPointItemModel
            {
                UserId = r.UserId,
                FullName = r.FullName,
                Email = r.Email,
                Phone = r.Phone,
                AccountId = r.AccountId,
                CurrentBalance = r.CurrentBalance,
                LifetimePoints = r.LifetimePoints,
                LastSyncedAt = r.LastSyncedAt
            }).ToList();

            return Result<GetCustomerLoyaltyPointsResponseModel>.Success(new GetCustomerLoyaltyPointsResponseModel
            {
                Items = items,
                TotalCount = totalCount,
                PageNo = pageNo.ClampPageNo(totalCount, request.PageSize),
                PageSize = request.PageSize
            });
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Admin_Domain] GetCustomerPointsPagedListAsync => Failed loading customer loyalty points.");
            return Result<GetCustomerLoyaltyPointsResponseModel>.SystemError("Could not load customer loyalty points.");
        }
    }

    public async Task<Result<AwardLoyaltyPointsResponseModel>> AwardPointsAsync(
        AwardLoyaltyPointsRequestModel request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (!await IsLoyaltyEnabledAsync(cancellationToken))
            {
                _logger.LogInformation(
                    "[Admin_Domain] AwardPointsAsync => Loyalty system is disabled. Skipping award. ReferenceId={ReferenceId}",
                    request.ReferenceId);
                return Result<AwardLoyaltyPointsResponseModel>.ValidationError(
                    "Loyalty system is currently disabled.");
            }

            if (string.IsNullOrWhiteSpace(_options.BaseUrl)
                || string.IsNullOrWhiteSpace(_options.SystemId)
                || string.IsNullOrWhiteSpace(_options.ApiKey))
            {
                _logger.LogWarning(
                    "[Admin_Domain] AwardPointsAsync => Loyalty API configuration is missing. ReferenceId={ReferenceId}",
                    request.ReferenceId);
                return Result<AwardLoyaltyPointsResponseModel>.ValidationError(
                    "Loyalty API configuration is missing.");
            }

            if (string.IsNullOrWhiteSpace(request.EventKey))
            {
                request.EventKey = _options.EventKey?.Trim() ?? string.Empty;
            }

            if (string.IsNullOrWhiteSpace(request.EventKey) || string.IsNullOrWhiteSpace(request.ExternalUserId))
            {
                return Result<AwardLoyaltyPointsResponseModel>.ValidationError(
                    "EventKey and ExternalUserId are required to award loyalty points.");
            }

            var apiResult = await SendLoyaltyRequestAsync<AwardLoyaltyPointsRequestModel, AwardLoyaltyPointsResponseModel>(
                HttpMethod.Post,
                "api/v1/events/process",
                request,
                nameof(AwardPointsAsync),
                cancellationToken);

            if (!apiResult.IsSuccess || apiResult.Data is null)
            {
                return apiResult;
            }

            if (int.TryParse(request.ExternalUserId, out var userId) && userId > 0)
            {
                await UpsertLocalBalanceAsync(
                    userId,
                    accountId: null,
                    apiResult.Data.CurrentBalance,
                    lifetimePoints: null,
                    cancellationToken);
            }

            _logger.LogInformation(
                "[Admin_Domain] AwardPointsAsync => Loyalty points awarded. EventKey={EventKey}, ReferenceId={ReferenceId}, CurrentBalance={CurrentBalance}",
                request.EventKey,
                request.ReferenceId,
                apiResult.Data.CurrentBalance);

            return apiResult;
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "[Admin_Domain] AwardPointsAsync => Unexpected error awarding loyalty points. ReferenceId={ReferenceId}",
                request.ReferenceId);
            return Result<AwardLoyaltyPointsResponseModel>.SystemError(
                "An unexpected error occurred while awarding loyalty points.");
        }
    }

    public async Task<Result<LookupCustomerBalanceResponseModel>> LookupBalanceAsync(
        LookupCustomerBalanceRequestModel request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (request.UserId <= 0)
            {
                return Result<LookupCustomerBalanceResponseModel>.ValidationError("User ID must be positive.");
            }

            if (!await IsLoyaltyEnabledAsync(cancellationToken))
            {
                return Result<LookupCustomerBalanceResponseModel>.ValidationError(
                    "Loyalty system is currently disabled.");
            }

            var externalUserId = request.UserId.ToString();
            var apiResult = await SendLoyaltyRequestAsync<object, LookupCustomerBalanceResponseModel>(
                HttpMethod.Get,
                $"api/v1/accounts/lookup/{Uri.EscapeDataString(externalUserId)}",
                body: null,
                nameof(LookupBalanceAsync),
                cancellationToken);

            if (!apiResult.IsSuccess || apiResult.Data is null)
            {
                return apiResult;
            }

            await UpsertLocalBalanceAsync(
                request.UserId,
                apiResult.Data.AccountId,
                apiResult.Data.CurrentBalance,
                apiResult.Data.LifetimePoints,
                cancellationToken);

            _logger.LogInformation(
                "[Admin_Domain] LookupBalanceAsync => Synced customer balance. UserId={UserId}, CurrentBalance={CurrentBalance}",
                request.UserId,
                apiResult.Data.CurrentBalance);

            return Result<LookupCustomerBalanceResponseModel>.Success(
                apiResult.Data,
                "Customer loyalty balance synced.");
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "[Admin_Domain] LookupBalanceAsync => Failed looking up customer balance. UserId={UserId}",
                request.UserId);
            return Result<LookupCustomerBalanceResponseModel>.SystemError("Could not look up customer loyalty balance.");
        }
    }

    public async Task<Result<GetActiveRewardsResponseModel>> GetActiveRewardsAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (!await IsLoyaltyEnabledAsync(cancellationToken))
            {
                return Result<GetActiveRewardsResponseModel>.ValidationError(
                    "Loyalty system is currently disabled.");
            }

            var apiResult = await SendLoyaltyRequestAsync<object, List<LoyaltyRewardItemModel>>(
                HttpMethod.Get,
                "api/v1/rewards/active",
                body: null,
                nameof(GetActiveRewardsAsync),
                cancellationToken);

            if (!apiResult.IsSuccess)
            {
                return Result<GetActiveRewardsResponseModel>.SystemError(apiResult.Message);
            }

            var activeItems = (apiResult.Data ?? new List<LoyaltyRewardItemModel>())
                .Where(r => r.IsActive)
                .ToList();

            return Result<GetActiveRewardsResponseModel>.Success(new GetActiveRewardsResponseModel
            {
                Items = activeItems
            });
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Admin_Domain] GetActiveRewardsAsync => Failed loading active rewards.");
            return Result<GetActiveRewardsResponseModel>.SystemError("Could not load active rewards.");
        }
    }

    public async Task<Result<ClaimLoyaltyRewardResponseModel>> ClaimRewardAsync(
        ClaimLoyaltyRewardRequestModel request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (request.UserId <= 0 || string.IsNullOrWhiteSpace(request.RewardId))
            {
                return Result<ClaimLoyaltyRewardResponseModel>.ValidationError(
                    "Customer and reward selection are required.");
            }

            if (!await IsLoyaltyEnabledAsync(cancellationToken))
            {
                return Result<ClaimLoyaltyRewardResponseModel>.ValidationError(
                    "Loyalty system is currently disabled.");
            }

            var referenceId = string.IsNullOrWhiteSpace(request.ReferenceId)
                ? $"claim-{request.UserId}-{DateTime.UtcNow:yyyyMMddHHmmss}"
                : request.ReferenceId.Trim();

            var payload = new ExternalClaimRewardRequest
            {
                ExternalUserId = request.UserId.ToString(),
                RewardId = request.RewardId.Trim(),
                ReferenceId = referenceId
            };

            var claimResult = await SendLoyaltyRequestAsync<ExternalClaimRewardRequest, ExternalClaimRewardResponse>(
                HttpMethod.Post,
                "api/v1/redemption/claim",
                payload,
                nameof(ClaimRewardAsync),
                cancellationToken);

            if (!claimResult.IsSuccess || claimResult.Data is null || !claimResult.Data.Success)
            {
                return Result<ClaimLoyaltyRewardResponseModel>.SystemError(
                    string.IsNullOrWhiteSpace(claimResult.Message)
                        ? "Unable to claim reward."
                        : claimResult.Message);
            }

            var lookupResult = await LookupBalanceAsync(
                new LookupCustomerBalanceRequestModel { UserId = request.UserId },
                cancellationToken);

            var updatedBalance = lookupResult.Data?.CurrentBalance ?? 0;
            var lifetimePoints = lookupResult.Data?.LifetimePoints ?? 0;

            _logger.LogInformation(
                "[Admin_Domain] ClaimRewardAsync => Reward claimed successfully. UserId={UserId}, RewardId={RewardId}, UpdatedBalance={UpdatedBalance}",
                request.UserId,
                request.RewardId,
                updatedBalance);

            return Result<ClaimLoyaltyRewardResponseModel>.Success(
                new ClaimLoyaltyRewardResponseModel
                {
                    Success = true,
                    UpdatedBalance = updatedBalance,
                    LifetimePoints = lifetimePoints
                },
                "Reward claimed successfully.");
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "[Admin_Domain] ClaimRewardAsync => Failed claiming reward. UserId={UserId}, RewardId={RewardId}",
                request.UserId,
                request.RewardId);
            return Result<ClaimLoyaltyRewardResponseModel>.SystemError("Could not claim reward.");
        }
    }

    private async Task<Result<TResponse>> SendLoyaltyRequestAsync<TRequest, TResponse>(
        HttpMethod method,
        string relativePath,
        TRequest? body,
        string callerMethod,
        CancellationToken cancellationToken)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(_options.BaseUrl)
                || string.IsNullOrWhiteSpace(_options.SystemId)
                || string.IsNullOrWhiteSpace(_options.ApiKey))
            {
                _logger.LogWarning(
                    "[Admin_Domain] {CallerMethod} => Loyalty API configuration is missing.",
                    callerMethod);
                return Result<TResponse>.ValidationError("Loyalty API configuration is missing.");
            }

            var client = _httpClientFactory.CreateClient(HttpClientName);
            using var message = new HttpRequestMessage(method, relativePath);

            if (!message.Headers.Contains("x-system-id") && !client.DefaultRequestHeaders.Contains("x-system-id"))
            {
                message.Headers.Add("x-system-id", _options.SystemId.Trim());
            }

            if (!message.Headers.Contains("x-api-key") && !client.DefaultRequestHeaders.Contains("x-api-key"))
            {
                message.Headers.Add("x-api-key", _options.ApiKey.Trim());
            }

            if (body is not null && method != HttpMethod.Get)
            {
                message.Content = JsonContent.Create(body);
            }

            using var response = await client.SendAsync(message, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogWarning(
                    "[Admin_Domain] {CallerMethod} => Loyalty API returned error. Path={Path}, StatusCode={StatusCode}, Body={Body}",
                    callerMethod,
                    relativePath,
                    (int)response.StatusCode,
                    errorBody);
                return Result<TResponse>.SystemError(
                    string.IsNullOrWhiteSpace(errorBody)
                        ? "Loyalty service request failed."
                        : errorBody);
            }

            var data = await response.Content.ReadFromJsonAsync<TResponse>(cancellationToken: cancellationToken);
            if (data is null)
            {
                _logger.LogWarning(
                    "[Admin_Domain] {CallerMethod} => Empty response from loyalty API. Path={Path}",
                    callerMethod,
                    relativePath);
                return Result<TResponse>.SystemError("Invalid response received from loyalty service.");
            }

            return Result<TResponse>.Success(data);
        }
        catch (TaskCanceledException exception)
        {
            _logger.LogWarning(
                exception,
                "[Admin_Domain] {CallerMethod} => Loyalty API request timed out. Path={Path}",
                callerMethod,
                relativePath);
            return Result<TResponse>.SystemError("Loyalty service request timed out.");
        }
        catch (HttpRequestException exception)
        {
            _logger.LogError(
                exception,
                "[Admin_Domain] {CallerMethod} => Failed to reach loyalty API. Path={Path}",
                callerMethod,
                relativePath);
            return Result<TResponse>.SystemError("Unable to connect to loyalty service.");
        }
    }

    private async Task UpsertLocalBalanceAsync(
        int userId,
        string? accountId,
        decimal currentBalance,
        decimal? lifetimePoints,
        CancellationToken cancellationToken)
    {
        var nowUtc = DateTime.UtcNow;
        var existing = await _database.TblCustomerLoyaltyPoints
            .FirstOrDefaultAsync(lp => lp.UserId == userId, cancellationToken);

        if (existing is null)
        {
            _database.TblCustomerLoyaltyPoints.Add(new TblCustomerLoyaltyPoint
            {
                UserId = userId,
                AccountId = accountId,
                CurrentBalance = currentBalance,
                LifetimePoints = lifetimePoints ?? currentBalance,
                LastSyncedAt = nowUtc,
                UpdatedAt = nowUtc
            });
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(accountId))
            {
                existing.AccountId = accountId;
            }

            existing.CurrentBalance = currentBalance;
            if (lifetimePoints.HasValue)
            {
                existing.LifetimePoints = lifetimePoints.Value;
            }

            existing.LastSyncedAt = nowUtc;
            existing.UpdatedAt = nowUtc;
        }

        await _database.SaveChangesAsync(cancellationToken);
    }

    private sealed class CustomerLoyaltyPointRecord
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string? AccountId { get; set; }
        public decimal CurrentBalance { get; set; }
        public decimal LifetimePoints { get; set; }
        public DateTime? LastSyncedAt { get; set; }
        public int TotalCount { get; set; }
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
    }
}
