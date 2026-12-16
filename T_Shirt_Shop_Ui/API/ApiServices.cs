using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using T_Shirt_Shop_Model.Features.Auth;
using T_Shirt_Shop_Model.Features.Users;
using T_Shirt_Shop_Shared;
using T_Shirt_Shop_Ui.Services;

namespace T_Shirt_Shop_Ui.API;

public sealed class ApiServices
{
    public const string ApiClientName = "TShirtShopApi";

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly AuthSessionStore _sessionStore;
    private readonly CircuitSessionAccessor _sessionAccessor;
    private readonly ILogger<ApiServices> _logger;

    public ApiServices(
        IHttpClientFactory httpClientFactory,
        AuthSessionStore sessionStore,
        CircuitSessionAccessor sessionAccessor,
        ILogger<ApiServices> logger)
    {
        _httpClientFactory = httpClientFactory;
        _sessionStore = sessionStore;
        _sessionAccessor = sessionAccessor;
        _logger = logger;
    }

    public Task<Result<LoginResponseModel>> LoginAsync(
        LoginRequestModel request,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<LoginRequestModel, LoginResponseModel>(
            HttpMethod.Post,
            "api/auth/login",
            request,
            requiresAuth: false,
            explicitSessionId: null,
            cancellationToken);
    }

    public Task<Result<LogoutResponseModel>> LogoutAsync(
        string? explicitSessionId = null,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<LogoutRequestModel, LogoutResponseModel>(
            HttpMethod.Post,
            "api/auth/logout",
            new LogoutRequestModel(),
            requiresAuth: true,
            explicitSessionId: explicitSessionId,
            cancellationToken);
    }

    public Task<Result<GetCurrentAdminResponseModel>> GetCurrentAdminAsync(
        string? explicitSessionId = null,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<object, GetCurrentAdminResponseModel>(
            HttpMethod.Get,
            "api/auth/me",
            body: null,
            requiresAuth: true,
            explicitSessionId: explicitSessionId,
            cancellationToken);
    }

    public Task<Result<GetCurrentPermissionsResponseModel>> GetPermissionsAsync(
        string? explicitSessionId = null,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<object, GetCurrentPermissionsResponseModel>(
            HttpMethod.Get,
            "api/auth/permissions",
            body: null,
            requiresAuth: true,
            explicitSessionId: explicitSessionId,
            cancellationToken);
    }

    public Task<Result<GetAdminDashboardResponseModel>> GetDashboardSummaryAsync(
        CancellationToken cancellationToken = default)
    {
        return SendAsync<object, GetAdminDashboardResponseModel>(
            HttpMethod.Get,
            "api/admin/dashboard/summary",
            body: null,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    public Task<Result<GetUsersPagedListResponseModel>> GetUsersPagedListAsync(
        GetUsersPagedListRequestModel request,
        CancellationToken cancellationToken = default)
    {
        var query = $"?pageNo={request.PageNo}&pageSize={request.PageSize}"
                    + (string.IsNullOrWhiteSpace(request.SearchTerm)
                        ? string.Empty
                        : $"&searchTerm={Uri.EscapeDataString(request.SearchTerm.Trim())}")
                    + (string.IsNullOrWhiteSpace(request.Role)
                        ? string.Empty
                        : $"&role={Uri.EscapeDataString(request.Role.Trim())}");

        return SendAsync<object, GetUsersPagedListResponseModel>(
            HttpMethod.Get,
            $"api/admin/users{query}",
            body: null,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    public Task<Result<CreateUserResponseModel>> CreateUserAsync(
        CreateUserRequestModel request,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<CreateUserRequestModel, CreateUserResponseModel>(
            HttpMethod.Post,
            "api/admin/users",
            request,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    public Task<Result<GetRolesResponseModel>> GetRolesAsync(
        CancellationToken cancellationToken = default)
    {
        return SendAsync<object, GetRolesResponseModel>(
            HttpMethod.Get,
            "api/admin/users/roles",
            body: null,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    private async Task<Result<TResponse>> SendAsync<TRequest, TResponse>(
        HttpMethod method,
        string relativeUrl,
        TRequest? body,
        bool requiresAuth,
        string? explicitSessionId,
        CancellationToken cancellationToken)
    {
        try
        {
            var client = _httpClientFactory.CreateClient(ApiClientName);
            using var message = new HttpRequestMessage(method, relativeUrl);

            if (requiresAuth)
            {
                var sessionId = explicitSessionId ?? _sessionAccessor.SessionId;
                var session = _sessionStore.GetSession(sessionId);
                if (session is null || string.IsNullOrWhiteSpace(session.AccessToken))
                {
                    return Result<TResponse>.UnauthorizedError("Your session has expired. Please sign in again.");
                }

                message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
            }

            if (body is not null && method != HttpMethod.Get)
            {
                message.Content = JsonContent.Create(body);
            }

            using var response = await client.SendAsync(message, cancellationToken);
            return await ParseResponseAsync<TResponse>(response, explicitSessionId ?? _sessionAccessor.SessionId, requiresAuth, cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            _logger.LogError(
                exception,
                "[T_Shirt_Shop_Ui] SendAsync => Failed to reach API endpoint. Endpoint={Endpoint}",
                relativeUrl);
            return Result<TResponse>.SystemError("Unable to reach the server. Please verify the API is running and try again.");
        }
        catch (TaskCanceledException exception)
        {
            _logger.LogWarning(
                exception,
                "[T_Shirt_Shop_Ui] SendAsync => Request timed out or was cancelled. Endpoint={Endpoint}",
                relativeUrl);
            return Result<TResponse>.SystemError("The request timed out. Please try again.");
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "[T_Shirt_Shop_Ui] SendAsync => Unexpected API communication error. Endpoint={Endpoint}",
                relativeUrl);
            return Result<TResponse>.SystemError("An unexpected error occurred. Please try again.");
        }
    }

    private async Task<Result<TResponse>> ParseResponseAsync<TResponse>(
        HttpResponseMessage response,
        string? sessionId,
        bool requiresAuth,
        CancellationToken cancellationToken)
    {
        Result<TResponse>? parsed = null;
        try
        {
            parsed = await response.Content.ReadFromJsonAsync<Result<TResponse>>(cancellationToken: cancellationToken);
        }
        catch
        {
            // Fall back to status-code handling below when response body is empty or non-JSON.
        }

        if (response.IsSuccessStatusCode)
        {
            return parsed ?? Result<TResponse>.SystemError("Received an empty response from the server.");
        }

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            if (requiresAuth)
            {
                _sessionStore.RemoveSession(sessionId);
            }

            return parsed is not null && !string.IsNullOrWhiteSpace(parsed.Message)
                ? Result<TResponse>.InvalidCredentialsError(parsed.Message)
                : Result<TResponse>.UnauthorizedError("Your session has expired. Please sign in again.");
        }

        if (response.StatusCode == HttpStatusCode.Forbidden)
        {
            return parsed is not null && !string.IsNullOrWhiteSpace(parsed.Message)
                ? Result<TResponse>.UnauthorizedError(parsed.Message)
                : Result<TResponse>.UnauthorizedError("You do not have permission to perform this action.");
        }

        if (parsed is not null && !string.IsNullOrWhiteSpace(parsed.Message))
        {
            return parsed;
        }

        return Result<TResponse>.Error("Unable to complete the request. Please try again.");
    }
}
