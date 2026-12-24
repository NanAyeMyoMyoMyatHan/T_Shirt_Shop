using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Customer_Domain.Features.Customer.Auth;
using Customer_Domain.Features.Customer.Cart;
using Customer_Domain.Features.Customer.Catalog;
using Customer_Domain.Features.Customer.Notifications;
using Customer_Domain.Features.Customer.Orders;
using Customer_Domain.Features.Customer.Profile;

namespace Customer_Domain;

public static class FeatureManager
{
    public static void AddServices(this WebApplicationBuilder builder)
    {
        builder.Services.AddScoped<CustomerAuthValidationPolicy>();
        builder.Services.AddScoped<ICustomerAuthService, CustomerAuthService>();
        builder.Services.AddScoped<CustomerCatalogValidationPolicy>();
        builder.Services.AddScoped<ICustomerCatalogService, CustomerCatalogService>();
        builder.Services.AddScoped<ICustomerCartService, CustomerCartService>();
        builder.Services.AddScoped<CustomerOrderValidationPolicy>();
        builder.Services.AddScoped<ICustomerOrderService, CustomerOrderService>();
        builder.Services.AddScoped<ICustomerProfileService, CustomerProfileService>();
        builder.Services.AddScoped<CustomerNotificationValidationPolicy>();
        builder.Services.AddScoped<ICustomerNotificationService, CustomerNotificationService>();
    }
}
