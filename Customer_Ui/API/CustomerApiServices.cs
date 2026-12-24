using System.Net.Http.Headers;
using System.Net.Http.Json;
using Customer_Model.Features.Auth;
using Customer_Model.Features.Cart;
using Customer_Model.Features.Catalog;
using Customer_Model.Features.Notifications;
using Customer_Model.Features.Orders;
using Customer_Model.Features.Profile;
using Customer_Ui.Services;
using T_Shirt_Shop_Shared;

namespace Customer_Ui.API;

public sealed class CustomerApiServices
{
    public const string ApiClientName = "CustomerApi";

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly CustomerAuthSessionStore _sessionStore;
    private readonly CircuitSessionAccessor _sessionAccessor;
    private readonly ILogger<CustomerApiServices> _logger;

    public CustomerApiServices(
        IHttpClientFactory httpClientFactory,
        CustomerAuthSessionStore sessionStore,
        CircuitSessionAccessor sessionAccessor,
        ILogger<CustomerApiServices> logger)
    {
        _httpClientFactory = httpClientFactory;
        _sessionStore = sessionStore;
        _sessionAccessor = sessionAccessor;
        _logger = logger;
    }

    public string ResolveAssetUrl(string? relativeOrAbsoluteUrl)
    {
        if (string.IsNullOrWhiteSpace(relativeOrAbsoluteUrl))
        {
            return string.Empty;
        }

        if (Uri.TryCreate(relativeOrAbsoluteUrl, UriKind.Absolute, out _))
        {
            return relativeOrAbsoluteUrl;
        }

        var client = _httpClientFactory.CreateClient(ApiClientName);
        if (client.BaseAddress is null)
        {
            return relativeOrAbsoluteUrl;
        }

        return new Uri(client.BaseAddress, relativeOrAbsoluteUrl.TrimStart('/')).ToString();
    }

    // Auth
    public Task<Result<CustomerLoginResponseModel>> LoginAsync(
        CustomerLoginRequestModel request,
        CancellationToken cancellationToken = default) =>
        SendAsync<CustomerLoginRequestModel, CustomerLoginResponseModel>(
            HttpMethod.Post, "api/auth/login", request, requiresAuth: false, null, cancellationToken);

    public Task<Result<CustomerRegisterResponseModel>> RegisterAsync(
        CustomerRegisterRequestModel request,
        CancellationToken cancellationToken = default) =>
        SendAsync<CustomerRegisterRequestModel, CustomerRegisterResponseModel>(
            HttpMethod.Post, "api/auth/register", request, requiresAuth: false, null, cancellationToken);

    public Task<Result<CustomerLogoutResponseModel>> LogoutAsync(
        string? explicitSessionId = null,
        CancellationToken cancellationToken = default) =>
        SendAsync<CustomerLogoutRequestModel, CustomerLogoutResponseModel>(
            HttpMethod.Post, "api/auth/logout", new CustomerLogoutRequestModel(), requiresAuth: true, explicitSessionId, cancellationToken);

    public Task<Result<GetCurrentCustomerResponseModel>> GetCurrentCustomerAsync(
        string? explicitSessionId = null,
        CancellationToken cancellationToken = default) =>
        SendAsync<object, GetCurrentCustomerResponseModel>(
            HttpMethod.Get, "api/auth/me", null, requiresAuth: true, explicitSessionId, cancellationToken);

    public Task<Result<UpdateCustomerProfileResponseModel>> UpdateProfileAsync(
        UpdateCustomerProfileRequestModel request,
        CancellationToken cancellationToken = default) =>
        SendAsync<UpdateCustomerProfileRequestModel, UpdateCustomerProfileResponseModel>(
            HttpMethod.Put, "api/auth/profile", request, requiresAuth: true, null, cancellationToken);

    public Task<Result<ChangeCustomerPasswordResponseModel>> ChangePasswordAsync(
        ChangeCustomerPasswordRequestModel request,
        CancellationToken cancellationToken = default) =>
        SendAsync<ChangeCustomerPasswordRequestModel, ChangeCustomerPasswordResponseModel>(
            HttpMethod.Post, "api/auth/change-password", request, requiresAuth: true, null, cancellationToken);

    public async Task<Result<UploadCustomerProfilePhotoResponseModel>> UploadProfilePhotoAsync(
        Stream fileStream,
        string fileName,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var session = _sessionStore.GetSession(_sessionAccessor.SessionId);
            if (session is null || string.IsNullOrWhiteSpace(session.AccessToken))
            {
                return Result<UploadCustomerProfilePhotoResponseModel>.UnauthorizedError("Please sign in to continue.");
            }

            var client = _httpClientFactory.CreateClient(ApiClientName);
            using var formContent = new MultipartFormDataContent();
            using var streamContent = new StreamContent(fileStream);
            streamContent.Headers.ContentType = new MediaTypeHeaderValue(
                string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType);
            formContent.Add(streamContent, "Photo", fileName);

            using var requestMessage = new HttpRequestMessage(HttpMethod.Post, "api/auth/profile-photo")
            {
                Content = formContent
            };
            requestMessage.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);

            using var response = await client.SendAsync(requestMessage, cancellationToken);
            var parsed = await response.Content.ReadFromJsonAsync<Result<UploadCustomerProfilePhotoResponseModel>>(
                cancellationToken: cancellationToken);

            return parsed ?? Result<UploadCustomerProfilePhotoResponseModel>.Error("Unable to upload profile photo.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Customer_Ui] UploadProfilePhotoAsync => Failed uploading profile photo.");
            return Result<UploadCustomerProfilePhotoResponseModel>.SystemError("Unable to upload profile photo right now.");
        }
    }

    // Catalog
    public Task<Result<GetCustomerProductsResponseModel>> GetProductsAsync(
        GetCustomerProductsRequestModel request,
        CancellationToken cancellationToken = default)
    {
        var query = new List<string>
        {
            $"pageNo={request.PageNo}",
            $"pageSize={request.PageSize}"
        };

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            query.Add($"search={Uri.EscapeDataString(request.Search.Trim())}");
        }

        if (request.CategoryId.HasValue && request.CategoryId.Value > 0)
        {
            query.Add($"categoryId={request.CategoryId.Value}");
        }

        if (request.ColorId.HasValue && request.ColorId.Value > 0)
        {
            query.Add($"colorId={request.ColorId.Value}");
        }

        if (request.SizeId.HasValue && request.SizeId.Value > 0)
        {
            query.Add($"sizeId={request.SizeId.Value}");
        }

        if (request.MinPrice.HasValue && request.MinPrice.Value > 0)
        {
            query.Add($"minPrice={request.MinPrice.Value}");
        }

        if (request.MaxPrice.HasValue && request.MaxPrice.Value > 0)
        {
            query.Add($"maxPrice={request.MaxPrice.Value}");
        }

        if (request.InStockOnly == true)
        {
            query.Add("inStockOnly=true");
        }

        if (!string.IsNullOrWhiteSpace(request.SortBy))
        {
            query.Add($"sortBy={Uri.EscapeDataString(request.SortBy)}");
        }

        return SendAsync<object, GetCustomerProductsResponseModel>(
            HttpMethod.Get,
            $"api/products?{string.Join("&", query)}",
            null,
            requiresAuth: false,
            null,
            cancellationToken);
    }

    public Task<Result<GetCustomerProductDetailResponseModel>> GetProductDetailAsync(
        int productId,
        CancellationToken cancellationToken = default) =>
        SendAsync<object, GetCustomerProductDetailResponseModel>(
            HttpMethod.Get, $"api/products/{productId}", null, requiresAuth: false, null, cancellationToken);

    public Task<Result<GetBestSellingProductsResponseModel>> GetBestSellingProductsAsync(
        GetBestSellingProductsRequestModel request,
        CancellationToken cancellationToken = default)
    {
        var topCount = Math.Clamp(request?.TopCount ?? 4, 1, 20);
        return SendAsync<object, GetBestSellingProductsResponseModel>(
            HttpMethod.Get, $"api/products/best-sellers?topCount={topCount}", null, requiresAuth: false, null, cancellationToken);
    }

    // Cart
    public Task<Result<GetCartResponseModel>> GetCartAsync(CancellationToken cancellationToken = default) =>
        SendAsync<object, GetCartResponseModel>(
            HttpMethod.Get, "api/cart", null, requiresAuth: true, null, cancellationToken);

    public Task<Result<AddToCartResponseModel>> AddToCartAsync(
        AddToCartRequestModel request,
        CancellationToken cancellationToken = default) =>
        SendAsync<AddToCartRequestModel, AddToCartResponseModel>(
            HttpMethod.Post, "api/cart/add", request, requiresAuth: true, null, cancellationToken);

    public Task<Result<UpdateCartItemResponseModel>> UpdateCartItemAsync(
        UpdateCartItemRequestModel request,
        CancellationToken cancellationToken = default) =>
        SendAsync<UpdateCartItemRequestModel, UpdateCartItemResponseModel>(
            HttpMethod.Put, "api/cart/update", request, requiresAuth: true, null, cancellationToken);

    public Task<Result<RemoveCartItemResponseModel>> RemoveCartItemAsync(
        int cartItemId,
        CancellationToken cancellationToken = default) =>
        SendAsync<object, RemoveCartItemResponseModel>(
            HttpMethod.Delete, $"api/cart/remove/{cartItemId}", null, requiresAuth: true, null, cancellationToken);

    // Orders
    public Task<Result<GetCustomerOrdersResponseModel>> GetMyOrdersAsync(
        GetCustomerOrdersRequestModel request,
        CancellationToken cancellationToken = default)
    {
        var query = $"pageNo={request.PageNo}&pageSize={request.PageSize}";
        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            query += $"&status={Uri.EscapeDataString(request.Status)}";
        }

        return SendAsync<object, GetCustomerOrdersResponseModel>(
            HttpMethod.Get, $"api/orders?{query}", null, requiresAuth: true, null, cancellationToken);
    }

    public Task<Result<GetCustomerOrderDetailResponseModel>> GetOrderDetailAsync(
        int orderId,
        CancellationToken cancellationToken = default) =>
        SendAsync<object, GetCustomerOrderDetailResponseModel>(
            HttpMethod.Get, $"api/orders/{orderId}", null, requiresAuth: true, null, cancellationToken);

    public Task<Result<PlaceOrderResponseModel>> PlaceOrderAsync(
        PlaceOrderRequestModel request,
        CancellationToken cancellationToken = default) =>
        SendAsync<PlaceOrderRequestModel, PlaceOrderResponseModel>(
            HttpMethod.Post, "api/orders/place", request, requiresAuth: true, null, cancellationToken);

    public Task<Result<CancelCustomerOrderResponseModel>> CancelOrderAsync(
        CancelCustomerOrderRequestModel request,
        CancellationToken cancellationToken = default) =>
        SendAsync<CancelCustomerOrderRequestModel, CancelCustomerOrderResponseModel>(
            HttpMethod.Post, "api/orders/cancel", request, requiresAuth: true, null, cancellationToken);

    public async Task<Result<UploadPaymentProofResponseModel>> UploadPaymentProofAsync(
        Stream fileStream,
        string fileName,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var client = _httpClientFactory.CreateClient(ApiClientName);
            using var requestMessage = new HttpRequestMessage(HttpMethod.Post, "api/orders/upload-proof");

            var session = _sessionStore.GetSession(_sessionAccessor.SessionId);
            if (session is null || string.IsNullOrWhiteSpace(session.AccessToken))
            {
                return Result<UploadPaymentProofResponseModel>.UnauthorizedError("Your session has expired. Please sign in again.");
            }

            requestMessage.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);

            using var content = new MultipartFormDataContent();
            using var streamContent = new StreamContent(fileStream);
            if (!string.IsNullOrWhiteSpace(contentType))
            {
                streamContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);
            }

            content.Add(streamContent, "file", fileName);
            requestMessage.Content = content;

            using var response = await client.SendAsync(requestMessage, cancellationToken);
            var payload = await response.Content.ReadFromJsonAsync<Result<UploadPaymentProofResponseModel>>(cancellationToken: cancellationToken);
            return payload ?? Result<UploadPaymentProofResponseModel>.SystemError("Unexpected response from server.");
        }
        catch (Exception)
        {
            return Result<UploadPaymentProofResponseModel>.SystemError("Could not upload receipt screenshot.");
        }
    }

    // Profile & Loyalty
    public Task<Result<GetCustomerAddressesResponseModel>> GetAddressesAsync(CancellationToken cancellationToken = default) =>
        SendAsync<object, GetCustomerAddressesResponseModel>(
            HttpMethod.Get, "api/profile/addresses", null, requiresAuth: true, null, cancellationToken);

    public Task<Result<SaveCustomerAddressResponseModel>> SaveAddressAsync(
        SaveCustomerAddressRequestModel request,
        CancellationToken cancellationToken = default) =>
        SendAsync<SaveCustomerAddressRequestModel, SaveCustomerAddressResponseModel>(
            HttpMethod.Post, "api/profile/addresses", request, requiresAuth: true, null, cancellationToken);

    public Task<Result<DeleteCustomerAddressResponseModel>> DeleteAddressAsync(
        int addressId,
        CancellationToken cancellationToken = default) =>
        SendAsync<object, DeleteCustomerAddressResponseModel>(
            HttpMethod.Delete, $"api/profile/addresses/{addressId}", null, requiresAuth: true, null, cancellationToken);

    public Task<Result<GetCustomerLoyaltyResponseModel>> GetLoyaltyAsync(CancellationToken cancellationToken = default) =>
        SendAsync<object, GetCustomerLoyaltyResponseModel>(
            HttpMethod.Get, "api/profile/loyalty", null, requiresAuth: true, null, cancellationToken);

    public Task<Result<GetCustomerRewardsResponseModel>> GetRewardsAsync(CancellationToken cancellationToken = default) =>
        SendAsync<object, GetCustomerRewardsResponseModel>(
            HttpMethod.Get, "api/profile/rewards", null, requiresAuth: true, null, cancellationToken);

    public Task<Result<ClaimCustomerRewardResponseModel>> ClaimRewardAsync(
        ClaimCustomerRewardRequestModel request,
        CancellationToken cancellationToken = default) =>
        SendAsync<ClaimCustomerRewardRequestModel, ClaimCustomerRewardResponseModel>(
            HttpMethod.Post, "api/profile/rewards/claim", request, requiresAuth: true, null, cancellationToken);

    public Task<Result<SubmitContactFeedbackResponseModel>> SubmitContactFeedbackAsync(
        SubmitContactFeedbackRequestModel request,
        CancellationToken cancellationToken = default) =>
        SendAsync<SubmitContactFeedbackRequestModel, SubmitContactFeedbackResponseModel>(
            HttpMethod.Post, "api/profile/contact", request, requiresAuth: false, null, cancellationToken);

    // Push Notifications
    public Task<Result<SubscribeNotificationTopicResponseModel>> SubscribeNotificationTopicAsync(
        SubscribeNotificationTopicRequestModel request,
        CancellationToken cancellationToken = default) =>
        SendAsync<SubscribeNotificationTopicRequestModel, SubscribeNotificationTopicResponseModel>(
            HttpMethod.Post, "api/notifications/subscribe-topic", request, requiresAuth: true, null, cancellationToken);

    private async Task<Result<TResponse>> SendAsync<TRequest, TResponse>(
        HttpMethod method,
        string relativeUri,
        TRequest? body,
        bool requiresAuth,
        string? explicitSessionId,
        CancellationToken cancellationToken)
    {
        try
        {
            var client = _httpClientFactory.CreateClient(ApiClientName);
            using var requestMessage = new HttpRequestMessage(method, relativeUri);

            if (requiresAuth)
            {
                var sessionId = explicitSessionId ?? _sessionAccessor.SessionId;
                var session = _sessionStore.GetSession(sessionId);
                if (session is null || string.IsNullOrWhiteSpace(session.AccessToken))
                {
                    return Result<TResponse>.UnauthorizedError("Please sign in to continue.");
                }

                requestMessage.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
            }

            if (body is not null && method != HttpMethod.Get)
            {
                requestMessage.Content = JsonContent.Create(body);
            }

            using var response = await client.SendAsync(requestMessage, cancellationToken);
            var parsed = await response.Content.ReadFromJsonAsync<Result<TResponse>>(cancellationToken: cancellationToken);
            if (parsed is not null)
            {
                return parsed;
            }

            return response.IsSuccessStatusCode
                ? Result<TResponse>.SystemError("Unable to read the server response.")
                : Result<TResponse>.Error("Request failed. Please try again.");
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "[Customer_Ui] SendAsync => Failed calling Customer API endpoint {Endpoint}",
                relativeUri);
            return Result<TResponse>.SystemError("Unable to reach the server right now. Please try again shortly.");
        }
    }
}
