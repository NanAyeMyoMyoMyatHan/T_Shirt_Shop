using System.Reflection;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components.Authorization;
using Serilog;
using T_Shirt_Shop_Shared.Notifications;
using Customer_Ui.API;
using Customer_Ui.Components;
using Customer_Ui.Services;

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
        Log.Fatal("[Customer_Ui] Main => ApiSettings:BaseUrl configuration is missing.");
        return;
    }

    builder.Services.AddRazorComponents()
        .AddInteractiveServerComponents();

    builder.Services.AddHttpClient(CustomerApiServices.ApiClientName, client =>
    {
        client.BaseAddress = new Uri(apiBaseUrl.TrimEnd('/') + "/");
        client.Timeout = TimeSpan.FromSeconds(30);
    });

    builder.Services.AddHttpContextAccessor();
    builder.Services.AddSingleton<CustomerAuthSessionStore>();
    builder.Services.AddScoped<CircuitSessionAccessor>();
    builder.Services.AddScoped<StorefrontStateService>();
    builder.Services.AddScoped<UiNotificationService>();
    builder.Services.AddScoped<CustomerApiServices>();

    builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
        .AddCookie(options =>
        {
            options.Cookie.Name = "Everyday.CustomerAuth";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            options.LoginPath = "/login";
            options.ExpireTimeSpan = TimeSpan.FromMinutes(60);
            options.SlidingExpiration = true;
        });

    builder.Services.AddAuthorization();
    builder.Services.AddCascadingAuthenticationState();
    builder.Services.AddScoped<CustomerAuthenticationStateProvider>();
    builder.Services.AddScoped<AuthenticationStateProvider>(sp =>
        sp.GetRequiredService<CustomerAuthenticationStateProvider>());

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
        bool? rememberMe,
        string? returnUrl,
        CustomerAuthSessionStore sessionStore,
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

        var principal = CustomerAuthenticationStateProvider.BuildPrincipal(session);
        var properties = new AuthenticationProperties
        {
            IsPersistent = rememberMe ?? false,
            ExpiresUtc = new DateTimeOffset(DateTime.SpecifyKind(session.ExpiresAt, DateTimeKind.Utc))
        };

        await httpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            properties);

        var safeTarget = !string.IsNullOrWhiteSpace(returnUrl)
                         && Uri.IsWellFormedUriString(returnUrl, UriKind.Relative)
                         && returnUrl.StartsWith('/')
                         && !returnUrl.StartsWith("//")
            ? returnUrl
            : "/";

        return Results.Redirect(safeTarget);
    }).AllowAnonymous();

    app.MapGet("/bff/logout", async (
        CustomerAuthSessionStore sessionStore,
        CustomerApiServices apiServices,
        HttpContext httpContext) =>
    {
        var sessionId = httpContext.User.FindFirst(CustomerAuthenticationStateProvider.SessionIdClaimType)?.Value;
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

    Log.Information("[Customer_Ui] Main => UI started.");
    app.Run();
    Log.Information("[Customer_Ui] Main => UI stopped.");
}
catch (Exception exception)
{
    Log.Fatal(exception, "[Customer_Ui] Main => UI terminated unexpectedly.");
}
finally
{
    Log.CloseAndFlush();
}
