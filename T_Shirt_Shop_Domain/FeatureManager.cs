using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using T_Shirt_Shop_Domain.Features.User;

namespace T_Shirt_Shop_Domain;

public static class FeatureManager
{
    public static void AddServices(this WebApplicationBuilder builder)
    {
        builder.Services.AddScoped<IUserService, UserServices>();
        builder.Services.AddScoped<UserValidationPolicy>();
    }
}
