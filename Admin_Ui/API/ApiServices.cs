using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Admin_Model.Features.Auth;
using Admin_Model.Features.Colors;
using Admin_Model.Features.Feedback;
using Admin_Model.Features.Inventory;
using Admin_Model.Features.Loyalty;
using Admin_Model.Features.Notifications;
using Admin_Model.Features.Orders;
using Admin_Model.Features.Permissions;
using Admin_Model.Features.ProductImages;
using Admin_Model.Features.Products;
using Admin_Model.Features.ProductVariants;
using Admin_Model.Features.Sizes;
using Admin_Model.Features.Users;
using T_Shirt_Shop_Shared;
using Admin_Ui.Services;

namespace Admin_Ui.API;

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

    public Task<Result<UpdateCurrentAdminProfileResponseModel>> UpdateCurrentAdminProfileAsync(
        UpdateCurrentAdminProfileRequestModel request,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<UpdateCurrentAdminProfileRequestModel, UpdateCurrentAdminProfileResponseModel>(
            HttpMethod.Put,
            "api/auth/profile",
            request,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    public Task<Result<ChangeCurrentAdminPasswordResponseModel>> ChangeCurrentAdminPasswordAsync(
        ChangeCurrentAdminPasswordRequestModel request,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<ChangeCurrentAdminPasswordRequestModel, ChangeCurrentAdminPasswordResponseModel>(
            HttpMethod.Post,
            "api/auth/change-password",
            request,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    public async Task<Result<UploadAdminProfilePhotoResponseModel>> UploadAdminProfilePhotoAsync(
        Stream fileStream,
        string fileName,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var sessionId = _sessionAccessor.SessionId;
            var session = _sessionStore.GetSession(sessionId);
            if (session is null || string.IsNullOrWhiteSpace(session.AccessToken))
            {
                return Result<UploadAdminProfilePhotoResponseModel>.UnauthorizedError("Your session has expired. Please sign in again.");
            }

            var client = _httpClientFactory.CreateClient(ApiClientName);
            using var formContent = new MultipartFormDataContent();
            using var streamContent = new StreamContent(fileStream);
            streamContent.Headers.ContentType = new MediaTypeHeaderValue(
                string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType);
            formContent.Add(streamContent, "Photo", fileName);

            using var message = new HttpRequestMessage(HttpMethod.Post, "api/auth/profile-photo");
            message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
            message.Content = formContent;

            using var response = await client.SendAsync(message, cancellationToken);
            return await ParseResponseAsync<UploadAdminProfilePhotoResponseModel>(
                response,
                sessionId,
                true,
                cancellationToken);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Admin_Ui] UploadAdminProfilePhotoAsync => Failed uploading profile photo.");
            return Result<UploadAdminProfilePhotoResponseModel>.SystemError(
                "Failed to upload profile photo. Please try again.");
        }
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

    public Task<Result<GetUserResponseModel>> GetUserAsync(
        GetUserRequestModel request,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<object, GetUserResponseModel>(
            HttpMethod.Get,
            $"api/admin/users/detail?userId={request.UserId}",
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

    public Task<Result<UpdateUserResponseModel>> UpdateUserAsync(
        UpdateUserRequestModel request,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<UpdateUserRequestModel, UpdateUserResponseModel>(
            HttpMethod.Put,
            "api/admin/users",
            request,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    public Task<Result<DeleteUserResponseModel>> DeleteUserAsync(
        DeleteUserRequestModel request,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<DeleteUserRequestModel, DeleteUserResponseModel>(
            HttpMethod.Post,
            "api/admin/users/delete",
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

    public Task<Result<GetRolePermissionsResponseModel>> GetRolePermissionsAsync(
        GetRolePermissionsRequestModel request,
        CancellationToken cancellationToken = default)
    {
        var query = request.RoleId > 0 ? $"?roleId={request.RoleId}" : string.Empty;
        return SendAsync<object, GetRolePermissionsResponseModel>(
            HttpMethod.Get,
            $"api/admin/permissions/role-matrix{query}",
            body: null,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    public Task<Result<UpdateRolePermissionsResponseModel>> UpdateRolePermissionsAsync(
        UpdateRolePermissionsRequestModel request,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<UpdateRolePermissionsRequestModel, UpdateRolePermissionsResponseModel>(
            HttpMethod.Put,
            "api/admin/permissions/role-matrix",
            request,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    // Products
    public Task<Result<GetProductCategoriesResponseModel>> GetProductCategoriesAsync(
        CancellationToken cancellationToken = default)
    {
        return SendAsync<object, GetProductCategoriesResponseModel>(
            HttpMethod.Get,
            "api/admin/products/categories",
            body: null,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    public Task<Result<GetProductListSummaryResponseModel>> GetProductSummaryAsync(
        CancellationToken cancellationToken = default)
    {
        return SendAsync<object, GetProductListSummaryResponseModel>(
            HttpMethod.Get,
            "api/admin/products/summary",
            body: null,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    public Task<Result<GetProductsPagedListResponseModel>> GetProductsPagedListAsync(
        GetProductsPagedListRequestModel request,
        CancellationToken cancellationToken = default)
    {
        var query = $"?pageNo={request.PageNo}&pageSize={request.PageSize}"
                    + $"&statusFilter={Uri.EscapeDataString(request.StatusFilter ?? ProductStatusFilters.All)}"
                    + (string.IsNullOrWhiteSpace(request.SearchTerm)
                        ? string.Empty
                        : $"&searchTerm={Uri.EscapeDataString(request.SearchTerm.Trim())}");

        return SendAsync<object, GetProductsPagedListResponseModel>(
            HttpMethod.Get,
            $"api/admin/products{query}",
            body: null,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    public Task<Result<GetProductDetailResponseModel>> GetProductDetailAsync(
        int productId,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<object, GetProductDetailResponseModel>(
            HttpMethod.Get,
            $"api/admin/products/detail?productId={productId}",
            body: null,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    public Task<Result<CheckProductNameWarningResponseModel>> CheckSimilarProductNameAsync(
        string productName,
        int? excludeProductId = null,
        CancellationToken cancellationToken = default)
    {
        var query = $"?productName={Uri.EscapeDataString(productName)}"
                    + (excludeProductId.HasValue ? $"&excludeProductId={excludeProductId.Value}" : string.Empty);

        return SendAsync<object, CheckProductNameWarningResponseModel>(
            HttpMethod.Get,
            $"api/admin/products/check-similar{query}",
            body: null,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    public Task<Result<CreateProductResponseModel>> CreateProductAsync(
        CreateProductRequestModel request,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<CreateProductRequestModel, CreateProductResponseModel>(
            HttpMethod.Post,
            "api/admin/products",
            request,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    public Task<Result<UpdateProductResponseModel>> UpdateProductAsync(
        UpdateProductRequestModel request,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<UpdateProductRequestModel, UpdateProductResponseModel>(
            HttpMethod.Put,
            "api/admin/products",
            request,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    public Task<Result<ArchiveProductResponseModel>> ArchiveProductAsync(
        ArchiveProductRequestModel request,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<ArchiveProductRequestModel, ArchiveProductResponseModel>(
            HttpMethod.Post,
            "api/admin/products/archive",
            request,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    public Task<Result<ArchiveProductResponseModel>> RestoreProductAsync(
        RestoreProductRequestModel request,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<RestoreProductRequestModel, ArchiveProductResponseModel>(
            HttpMethod.Post,
            "api/admin/products/restore",
            request,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    public Task<Result<DeleteProductResponseModel>> DeleteProductAsync(
        DeleteProductRequestModel request,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<DeleteProductRequestModel, DeleteProductResponseModel>(
            HttpMethod.Post,
            "api/admin/products/delete",
            request,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    public async Task<Result<UploadProductImageResponseModel>> UploadProductImageAsync(
        Stream fileStream,
        string fileName,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var sessionId = _sessionAccessor.SessionId;
            var session = _sessionStore.GetSession(sessionId);
            if (session is null || string.IsNullOrWhiteSpace(session.AccessToken))
            {
                return Result<UploadProductImageResponseModel>.UnauthorizedError("Your session has expired. Please sign in again.");
            }

            var client = _httpClientFactory.CreateClient(ApiClientName);
            using var formContent = new MultipartFormDataContent();
            using var streamContent = new StreamContent(fileStream);
            streamContent.Headers.ContentType = new MediaTypeHeaderValue(string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType);
            formContent.Add(streamContent, "file", fileName);

            using var message = new HttpRequestMessage(HttpMethod.Post, "api/admin/products/upload-image");
            message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
            message.Content = formContent;

            using var response = await client.SendAsync(message, cancellationToken);
            return await ParseResponseAsync<UploadProductImageResponseModel>(response, sessionId, true, cancellationToken);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Admin_Ui] UploadProductImageAsync => Failed uploading image.");
            return Result<UploadProductImageResponseModel>.SystemError("Failed to upload image. Please try again.");
        }
    }

    // Colors & Sizes
    public Task<Result<GetColorsResponseModel>> GetColorsAsync(CancellationToken cancellationToken = default)
    {
        return SendAsync<object, GetColorsResponseModel>(
            HttpMethod.Get,
            "api/admin/colors",
            body: null,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    public Task<Result<CreateColorResponseModel>> CreateColorAsync(
        CreateColorRequestModel request,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<CreateColorRequestModel, CreateColorResponseModel>(
            HttpMethod.Post,
            "api/admin/colors",
            request,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    public Task<Result<BulkCreateColorsResponseModel>> BulkCreateColorsAsync(
        BulkCreateColorsRequestModel request,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<BulkCreateColorsRequestModel, BulkCreateColorsResponseModel>(
            HttpMethod.Post,
            "api/admin/colors/bulk",
            request,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    public Task<Result<GetSizesResponseModel>> GetSizesAsync(CancellationToken cancellationToken = default)
    {
        return SendAsync<object, GetSizesResponseModel>(
            HttpMethod.Get,
            "api/admin/sizes",
            body: null,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    // Variants
    public Task<Result<GetProductVariantsResponseModel>> GetVariantsByProductAsync(
        int productId,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<object, GetProductVariantsResponseModel>(
            HttpMethod.Get,
            $"api/admin/variants?productId={productId}",
            body: null,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    public Task<Result<BulkCreateProductVariantsResponseModel>> BulkCreateVariantsAsync(
        BulkCreateProductVariantsRequestModel request,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<BulkCreateProductVariantsRequestModel, BulkCreateProductVariantsResponseModel>(
            HttpMethod.Post,
            "api/admin/variants/bulk",
            request,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    public Task<Result<UpdateProductVariantResponseModel>> UpdateVariantAsync(
        UpdateProductVariantRequestModel request,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<UpdateProductVariantRequestModel, UpdateProductVariantResponseModel>(
            HttpMethod.Put,
            "api/admin/variants",
            request,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    public Task<Result<DeleteProductVariantResponseModel>> DeleteVariantAsync(
        DeleteProductVariantRequestModel request,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<DeleteProductVariantRequestModel, DeleteProductVariantResponseModel>(
            HttpMethod.Post,
            "api/admin/variants/delete",
            request,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    // Inventory
    public Task<Result<GetInventoryPagedListResponseModel>> GetInventoryPagedListAsync(
        GetInventoryPagedListRequestModel request,
        CancellationToken cancellationToken = default)
    {
        var query = $"?pageNo={request.PageNo}&pageSize={request.PageSize}"
                    + $"&stockFilter={Uri.EscapeDataString(request.StockFilter ?? StockStatusFilters.All)}"
                    + (string.IsNullOrWhiteSpace(request.SearchTerm)
                        ? string.Empty
                        : $"&searchTerm={Uri.EscapeDataString(request.SearchTerm.Trim())}");

        return SendAsync<object, GetInventoryPagedListResponseModel>(
            HttpMethod.Get,
            $"api/admin/inventory{query}",
            body: null,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    public Task<Result<AdjustStockResponseModel>> AdjustStockAsync(
        AdjustStockRequestModel request,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<AdjustStockRequestModel, AdjustStockResponseModel>(
            HttpMethod.Post,
            "api/admin/inventory/adjust",
            request,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    public Task<Result<GetStockMovementsPagedListResponseModel>> GetStockMovementsAsync(
        GetStockMovementsPagedListRequestModel request,
        CancellationToken cancellationToken = default)
    {
        var query = $"?pageNo={request.PageNo}&pageSize={request.PageSize}"
                    + (request.ProductId.HasValue ? $"&productId={request.ProductId.Value}" : string.Empty)
                    + (request.VariantId.HasValue ? $"&variantId={request.VariantId.Value}" : string.Empty)
                    + (string.IsNullOrWhiteSpace(request.MovementType)
                        ? string.Empty
                        : $"&movementType={Uri.EscapeDataString(request.MovementType.Trim())}");

        return SendAsync<object, GetStockMovementsPagedListResponseModel>(
            HttpMethod.Get,
            $"api/admin/inventory/movements{query}",
            body: null,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    // Orders
    public Task<Result<GetOrderSummaryResponseModel>> GetOrderSummaryAsync(
        CancellationToken cancellationToken = default)
    {
        return SendAsync<object, GetOrderSummaryResponseModel>(
            HttpMethod.Get,
            "api/admin/orders/summary",
            body: null,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    public Task<Result<GetOrdersPagedListResponseModel>> GetOrdersPagedListAsync(
        GetOrdersPagedListRequestModel request,
        CancellationToken cancellationToken = default)
    {
        var query = $"?pageNo={request.PageNo}&pageSize={request.PageSize}"
                    + $"&statusFilter={Uri.EscapeDataString(request.StatusFilter ?? OrderStatusFilters.All)}"
                    + (string.IsNullOrWhiteSpace(request.SearchTerm)
                        ? string.Empty
                        : $"&searchTerm={Uri.EscapeDataString(request.SearchTerm.Trim())}");

        return SendAsync<object, GetOrdersPagedListResponseModel>(
            HttpMethod.Get,
            $"api/admin/orders{query}",
            body: null,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    public Task<Result<GetOrderDetailResponseModel>> GetOrderDetailAsync(
        int orderId,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<object, GetOrderDetailResponseModel>(
            HttpMethod.Get,
            $"api/admin/orders/detail?orderId={orderId}",
            body: null,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    public Task<Result<GetOrderCustomersResponseModel>> GetOrderCustomersAsync(
        string? searchTerm = null,
        CancellationToken cancellationToken = default)
    {
        var query = string.IsNullOrWhiteSpace(searchTerm)
            ? string.Empty
            : $"?searchTerm={Uri.EscapeDataString(searchTerm.Trim())}";

        return SendAsync<object, GetOrderCustomersResponseModel>(
            HttpMethod.Get,
            $"api/admin/orders/customers{query}",
            body: null,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    public Task<Result<GetOrderableVariantsResponseModel>> GetOrderableVariantsAsync(
        string? searchTerm = null,
        CancellationToken cancellationToken = default)
    {
        var query = string.IsNullOrWhiteSpace(searchTerm)
            ? string.Empty
            : $"?searchTerm={Uri.EscapeDataString(searchTerm.Trim())}";

        return SendAsync<object, GetOrderableVariantsResponseModel>(
            HttpMethod.Get,
            $"api/admin/orders/orderable-variants{query}",
            body: null,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    public Task<Result<CreateOrderResponseModel>> CreatePhoneOrderAsync(
        AdminCreatePhoneOrderRequestModel request,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<AdminCreatePhoneOrderRequestModel, CreateOrderResponseModel>(
            HttpMethod.Post,
            "api/admin/orders",
            request,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    public Task<Result<UpdateOrderStatusResponseModel>> UpdateOrderStatusAsync(
        UpdateOrderStatusRequestModel request,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<UpdateOrderStatusRequestModel, UpdateOrderStatusResponseModel>(
            HttpMethod.Put,
            "api/admin/orders/status",
            request,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    public Task<Result<CancelOrderResponseModel>> CancelOrderAsync(
        CancelOrderRequestModel request,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<CancelOrderRequestModel, CancelOrderResponseModel>(
            HttpMethod.Post,
            "api/admin/orders/cancel",
            request,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    public Task<Result<LoyaltySettingsResponseModel>> GetLoyaltySettingsAsync(
        CancellationToken cancellationToken = default)
    {
        return SendAsync<GetLoyaltySettingsRequestModel, LoyaltySettingsResponseModel>(
            HttpMethod.Post,
            "api/admin/loyalty/settings",
            new GetLoyaltySettingsRequestModel(),
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    public Task<Result<UpdateLoyaltyStatusResponseModel>> ToggleLoyaltySystemAsync(
        UpdateLoyaltyStatusRequestModel request,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<UpdateLoyaltyStatusRequestModel, UpdateLoyaltyStatusResponseModel>(
            HttpMethod.Post,
            "api/admin/loyalty/toggle",
            request,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    public Task<Result<GetCustomerLoyaltyPointsResponseModel>> GetCustomerLoyaltyPointsAsync(
        GetCustomerLoyaltyPointsRequestModel request,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<GetCustomerLoyaltyPointsRequestModel, GetCustomerLoyaltyPointsResponseModel>(
            HttpMethod.Post,
            "api/admin/loyalty/customers",
            request,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    public Task<Result<LookupCustomerBalanceResponseModel>> LookupCustomerBalanceAsync(
        LookupCustomerBalanceRequestModel request,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<LookupCustomerBalanceRequestModel, LookupCustomerBalanceResponseModel>(
            HttpMethod.Post,
            "api/admin/loyalty/customers/lookup",
            request,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    public Task<Result<GetActiveRewardsResponseModel>> GetActiveRewardsAsync(
        CancellationToken cancellationToken = default)
    {
        return SendAsync<GetActiveRewardsRequestModel, GetActiveRewardsResponseModel>(
            HttpMethod.Post,
            "api/admin/loyalty/rewards/active",
            new GetActiveRewardsRequestModel(),
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    public Task<Result<GetFeedbackPagedListResponseModel>> GetFeedbackPagedListAsync(
        GetFeedbackPagedListRequestModel request,
        CancellationToken cancellationToken = default)
    {
        var query = new List<string>
        {
            $"pageNo={Math.Max(DevCode.DefaultPageNo, request.PageNo)}",
            $"pageSize={request.PageSize.NormalizePageSize()}"
        };

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            query.Add($"searchTerm={Uri.EscapeDataString(request.SearchTerm.Trim())}");
        }

        if (!string.IsNullOrWhiteSpace(request.StatusFilter))
        {
            query.Add($"statusFilter={Uri.EscapeDataString(request.StatusFilter.Trim())}");
        }

        return SendAsync<object, GetFeedbackPagedListResponseModel>(
            HttpMethod.Get,
            $"api/admin/feedback?{string.Join('&', query)}",
            null,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    public Task<Result<UpdateFeedbackStatusResponseModel>> UpdateFeedbackStatusAsync(
        UpdateFeedbackStatusRequestModel request,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<UpdateFeedbackStatusRequestModel, UpdateFeedbackStatusResponseModel>(
            HttpMethod.Put,
            "api/admin/feedback/status",
            request,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    // Push Notifications
    public Task<Result<GetNotificationCustomersResponseModel>> GetNotificationTargetCustomersAsync(
        CancellationToken cancellationToken = default)
    {
        return SendAsync<object, GetNotificationCustomersResponseModel>(
            HttpMethod.Get,
            "api/admin/notifications/customers",
            body: null,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    public Task<Result<SendNotificationToUserResponseModel>> SendNotificationToUserAsync(
        SendNotificationToUserRequestModel request,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<SendNotificationToUserRequestModel, SendNotificationToUserResponseModel>(
            HttpMethod.Post,
            "api/admin/notifications/send-to-user",
            request,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    public Task<Result<SendNotificationToDeviceResponseModel>> SendNotificationToDeviceAsync(
        SendNotificationToDeviceRequestModel request,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<SendNotificationToDeviceRequestModel, SendNotificationToDeviceResponseModel>(
            HttpMethod.Post,
            "api/admin/notifications/send-to-device",
            request,
            requiresAuth: true,
            explicitSessionId: null,
            cancellationToken);
    }

    public Task<Result<SendNotificationToTopicResponseModel>> SendNotificationToTopicAsync(
        SendNotificationToTopicRequestModel request,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<SendNotificationToTopicRequestModel, SendNotificationToTopicResponseModel>(
            HttpMethod.Post,
            "api/admin/notifications/send-to-topic",
            request,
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
                "[Admin_Ui] SendAsync => Failed to reach API endpoint. Endpoint={Endpoint}",
                relativeUrl);
            return Result<TResponse>.SystemError("Unable to reach the server. Please verify the API is running and try again.");
        }
        catch (TaskCanceledException exception)
        {
            _logger.LogWarning(
                exception,
                "[Admin_Ui] SendAsync => Request timed out or was cancelled. Endpoint={Endpoint}",
                relativeUrl);
            return Result<TResponse>.SystemError("The request timed out. Please try again.");
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "[Admin_Ui] SendAsync => Unexpected API communication error. Endpoint={Endpoint}",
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
