using System.Reflection;
using Serilog;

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

    builder.Services.AddRazorComponents()
        .AddInteractiveServerComponents();

    builder.Services.AddHealthChecks();

    var app = builder.Build();

    if (!app.Environment.IsDevelopment())
    {
        app.UseExceptionHandler("/Error", createScopeForErrors: true);
        app.UseHsts();
    }

    app.UseHttpsRedirection();
    app.UseStaticFiles();
    app.UseAntiforgery();

    app.MapHealthChecks("/health").AllowAnonymous();

    app.MapRazorComponents<Customer_Ui.Components.App>()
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
