using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Serilog;
using T_Shirt_Shop_Database.AppDbContextModels;
using T_Shirt_Shop_Domain;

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

    var connectionString = builder.Configuration.GetConnectionString("TShirtShopDB");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        Log.Fatal("[T_Shirt_Shop_Api] Main => Required connection string TShirtShopDB is missing.");
        return;
    }

    builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));
    builder.AddServices();
    builder.Services.AddHealthChecks();
    builder.Services.AddControllers();
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen();

    var app = builder.Build();

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

    app.UseHttpsRedirection();
    app.UseAuthorization();
    app.MapControllers();
    app.MapHealthChecks("/health");

    Log.Information("[T_Shirt_Shop_Api] Main => API started.");
    app.Run();
    Log.Information("[T_Shirt_Shop_Api] Main => API stopped.");
}
catch (Exception exception)
{
    Log.Fatal(exception, "[T_Shirt_Shop_Api] Main => API terminated unexpectedly.");
}
finally
{
    Log.CloseAndFlush();
}
