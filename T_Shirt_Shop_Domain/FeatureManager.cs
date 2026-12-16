using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using T_Shirt_Shop_Domain.Features.Admin.Auth;
using T_Shirt_Shop_Domain.Features.Admin.Dashboard;
using T_Shirt_Shop_Domain.Features.Admin.User;

namespace T_Shirt_Shop_Domain;

public static class FeatureManager
{
    public static void AddServices(this WebApplicationBuilder builder)
    {
        builder.Services.AddScoped<IUserService, UserServices>();
        builder.Services.AddScoped<UserValidationPolicy>();

        builder.Services.AddScoped<IAuthService, AuthService>();
        builder.Services.AddScoped<AuthValidationPolicy>();
        builder.Services.AddScoped<IAdminDashboardService, AdminDashboardService>();
    }
}
