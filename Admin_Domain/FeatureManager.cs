using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Admin_Domain.Features.Admin.Auth;
using Admin_Domain.Features.Admin.Color;
using Admin_Domain.Features.Admin.Dashboard;
using Admin_Domain.Features.Admin.Feedback;
using Admin_Domain.Features.Admin.Inventory;
using Admin_Domain.Features.Admin.Loyalty;
using Admin_Domain.Features.Admin.Notification;
using Admin_Domain.Features.Admin.Order;
using Admin_Domain.Features.Admin.Permissions;
using Admin_Domain.Features.Admin.Product;
using Admin_Domain.Features.Admin.ProductVariant;
using Admin_Domain.Features.Admin.Size;
using Admin_Domain.Features.Admin.User;

namespace Admin_Domain;

public static class FeatureManager
{
    public static void AddServices(this WebApplicationBuilder builder)
    {
        builder.Services.AddScoped<IUserService, UserServices>();
        builder.Services.AddScoped<UserValidationPolicy>();

        builder.Services.AddScoped<IAuthService, AuthService>();
        builder.Services.AddScoped<AuthValidationPolicy>();
        builder.Services.AddScoped<IAdminDashboardService, AdminDashboardService>();

        builder.Services.AddScoped<IPermissionManagementService, PermissionManagementService>();
        builder.Services.AddScoped<PermissionValidationPolicy>();

        builder.Services.AddScoped<IProductService, ProductService>();
        builder.Services.AddScoped<ProductValidationPolicy>();

        builder.Services.AddScoped<IColorService, ColorService>();
        builder.Services.AddScoped<ColorValidationPolicy>();

        builder.Services.AddScoped<ISizeService, SizeService>();

        builder.Services.AddScoped<IProductVariantService, ProductVariantService>();
        builder.Services.AddScoped<ProductVariantValidationPolicy>();

        builder.Services.AddScoped<IInventoryService, InventoryService>();
        builder.Services.AddScoped<InventoryValidationPolicy>();

        builder.Services.AddScoped<ILoyaltyPointService, LoyaltyPointService>();
        builder.Services.AddScoped<IFeedbackService, FeedbackService>();
        builder.Services.AddScoped<IFirebaseNotificationService, FirebaseNotificationService>();
        builder.Services.AddScoped<NotificationValidationPolicy>();

        builder.Services.AddScoped<IOrderStockService, OrderStockService>();
        builder.Services.AddScoped<IOrderService, OrderService>();
        builder.Services.AddScoped<OrderValidationPolicy>();
    }
}
