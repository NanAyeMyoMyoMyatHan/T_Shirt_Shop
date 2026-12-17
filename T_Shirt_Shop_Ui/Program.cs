using System.Reflection;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components.Authorization;
using Serilog;
using T_Shirt_Shop_Shared.Notifications;
using T_Shirt_Shop_Ui.API;
using T_Shirt_Shop_Ui.Components;
using T_Shirt_Shop_Ui.Services;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console()
    .WriteTo.File(
        $"logs/{Assembly.GetEntryAssembly()?.GetName().Name}.log",
        rollingInterval: RollingInterval.Hour)
    .CreateLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);
    builder.Services.AddSerilog();

    var apiBaseUrl = builder.Configuration["ApiSettings:BaseUrl"];
    if (string.IsNullOrWhiteSpace(apiBaseUrl))
    {
        Log.Fatal("[T_Shirt_Shop_Ui] Main => ApiSettings:BaseUrl configuration is missing.");
        return;
    }

    builder.Services.AddRazorComponents()
        .AddInteractiveServerComponents();

    builder.Services.AddHttpClient(ApiServices.ApiClientName, client =>
    {
        client.BaseAddress = new Uri(apiBaseUrl.TrimEnd('/') + "/");
        client.Timeout = TimeSpan.FromSeconds(30);
    });

    builder.Services.AddHttpContextAccessor();
    builder.Services.AddSingleton<AuthSessionStore>();
    builder.Services.AddScoped<CircuitSessionAccessor>();
    builder.Services.AddScoped<UiNotificationService>();
    builder.Services.AddScoped<ApiServices>();

    builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
        .AddCookie(options =>
        {
            options.Cookie.Name = "Everyday.AdminAuth";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            options.LoginPath = "/login";
            options.AccessDeniedPath = "/access-denied";
            options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
            options.SlidingExpiration = true;
        });

    builder.Services.AddAuthorization();
    builder.Services.AddCascadingAuthenticationState();
    builder.Services.AddScoped<CustomAuthenticationStateProvider>();
    builder.Services.AddScoped<AuthenticationStateProvider>(sp =>
        sp.GetRequiredService<CustomAuthenticationStateProvider>());

    builder.Services.AddHealthChecks();

    var app = builder.Build();

    if (!app.Environment.IsDevelopment())
    {
        app.UseExceptionHandler("/Error", createScopeForErrors: true);
        app.UseHsts();
    }

    app.UseHttpsRedirection();
    app.UseStaticFiles();
    app.UseAuthentication();
    app.UseAuthorization();
    app.UseAntiforgery();

    app.MapGet("/bff/complete-login", async (
        string? key,
        AuthSessionStore sessionStore,
        HttpContext httpContext) =>
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return Results.Redirect("/login");
        }

        var session = sessionStore.CompleteHandoff(key);
        if (session is null)
        {
            return Results.Redirect("/login");
        }

        var principal = CustomAuthenticationStateProvider.BuildPrincipal(session);
        var properties = new AuthenticationProperties
        {
            IsPersistent = false,
            ExpiresUtc = new DateTimeOffset(DateTime.SpecifyKind(session.ExpiresAt, DateTimeKind.Utc))
        };

        await httpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            properties);

        return Results.Redirect("/admin/dashboard");
    }).AllowAnonymous();

    app.MapGet("/bff/logout", async (
        AuthSessionStore sessionStore,
        ApiServices apiServices,
        HttpContext httpContext) =>
    {
        var sessionId = httpContext.User.FindFirst(CustomAuthenticationStateProvider.SessionIdClaimType)?.Value;
        if (!string.IsNullOrWhiteSpace(sessionId))
        {
            await apiServices.LogoutAsync(sessionId, httpContext.RequestAborted);
            sessionStore.RemoveSession(sessionId);
        }

        await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Results.Redirect("/login");
    }).AllowAnonymous();

    app.MapHealthChecks("/health").AllowAnonymous();

    app.MapRazorComponents<App>()
        .AddInteractiveServerRenderMode();

    Log.Information("[T_Shirt_Shop_Ui] Main => UI started.");
    app.Run();
    Log.Information("[T_Shirt_Shop_Ui] Main => UI stopped.");
}
catch (Exception exception)
{
    Log.Fatal(exception, "[T_Shirt_Shop_Ui] Main => UI terminated unexpectedly.");
}
finally
{
    Log.CloseAndFlush();
}
