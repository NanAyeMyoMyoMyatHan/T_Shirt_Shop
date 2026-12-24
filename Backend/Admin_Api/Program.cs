using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.OpenApi.Models;
using FirebaseAdmin;
using Google.Apis.Auth.OAuth2;
using Serilog;
using Admin_Api.Authentication;
using Admin_Api.Authorization;
using Admin_Api.Services;
using T_Shirt_Shop_Database.AppDbContextModels;
using Admin_Domain;
using Admin_Domain.Features.Admin.Auth;
using Admin_Domain.Features.Admin.Loyalty;
using T_Shirt_Shop_Shared;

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
    var uploadRootPath = builder.Configuration["FileStorage:RootPath"];
    if (string.IsNullOrWhiteSpace(uploadRootPath))
    {
        uploadRootPath = @"D:\T_Shirt_Shop_Uploads";
    }

    Directory.CreateDirectory(uploadRootPath);
    Directory.CreateDirectory(Path.Combine(uploadRootPath, "products"));
    Directory.CreateDirectory(Path.Combine(uploadRootPath, "profiles"));

    builder.Services.AddSerilog();

    var connectionString = builder.Configuration.GetConnectionString("TShirtShopDB");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        Log.Fatal("[Admin_Api] Main => Required connection string TShirtShopDB is missing.");
        return;
    }

    var jwtSection = builder.Configuration.GetSection(JwtOptions.SectionName);
    var jwtOptions = jwtSection.Get<JwtOptions>();
    if (jwtOptions is null
        || string.IsNullOrWhiteSpace(jwtOptions.Issuer)
        || string.IsNullOrWhiteSpace(jwtOptions.Audience)
        || string.IsNullOrWhiteSpace(jwtOptions.SigningKey)
        || Encoding.UTF8.GetByteCount(jwtOptions.SigningKey) < 32)
    {
        Log.Fatal("[Admin_Api] Main => JWT configuration (Issuer, Audience, SigningKey >= 32 bytes) is missing or invalid.");
        return;
    }

    builder.Services.Configure<JwtOptions>(jwtSection);
    builder.Services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();

    builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));

    var configuredFirebaseKeyPath = builder.Configuration["Firebase:ServiceAccountKeyPath"];
    if (!string.IsNullOrWhiteSpace(configuredFirebaseKeyPath))
    {
        var firebaseKeyPath = Path.IsPathRooted(configuredFirebaseKeyPath)
            ? configuredFirebaseKeyPath
            : Path.GetFullPath(configuredFirebaseKeyPath, builder.Environment.ContentRootPath);

        if (File.Exists(firebaseKeyPath))
        {
            if (FirebaseApp.DefaultInstance is null)
            {
                FirebaseApp.Create(new AppOptions
                {
                    Credential = CredentialFactory
                        .FromFile<ServiceAccountCredential>(firebaseKeyPath)
                        .ToGoogleCredential()
                });
            }

            Log.Information("[Admin_Api] Main => FirebaseApp initialized successfully.");
        }
        else
        {
            Log.Warning(
                "[Admin_Api] Main => Firebase service account key file was not found. Path={KeyPath}",
                firebaseKeyPath);
        }
    }
    else
    {
        Log.Warning("[Admin_Api] Main => Firebase:ServiceAccountKeyPath is not configured. Firebase notifications are disabled.");
    }

    var loyaltySection = builder.Configuration.GetSection(LoyaltyOptions.SectionName);
    var loyaltyOptions = loyaltySection.Get<LoyaltyOptions>();
    builder.Services.Configure<LoyaltyOptions>(loyaltySection);
    builder.Services.AddHttpClient(LoyaltyPointService.HttpClientName, client =>
    {
        var baseUrl = loyaltyOptions?.BaseUrl?.Trim();
        if (!string.IsNullOrWhiteSpace(baseUrl) && Uri.TryCreate(baseUrl, UriKind.Absolute, out var baseUri))
        {
            client.BaseAddress = baseUri;
        }

        if (!string.IsNullOrWhiteSpace(loyaltyOptions?.SystemId))
        {
            client.DefaultRequestHeaders.Add("x-system-id", loyaltyOptions.SystemId.Trim());
        }

        if (!string.IsNullOrWhiteSpace(loyaltyOptions?.ApiKey))
        {
            client.DefaultRequestHeaders.Add("x-api-key", loyaltyOptions.ApiKey.Trim());
        }

        client.Timeout = TimeSpan.FromSeconds(30);
    });

    builder.AddServices();

    builder.Services.AddAuthentication(BearerJwtAuthenticationHandler.SchemeName)
        .AddScheme<AuthenticationSchemeOptions, BearerJwtAuthenticationHandler>(
            BearerJwtAuthenticationHandler.SchemeName,
            _ => { });

    builder.Services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
    builder.Services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();
    builder.Services.AddAuthorization();

    builder.Services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.OnRejected = async (context, cancellationToken) =>
        {
            context.HttpContext.Response.ContentType = "application/json";
            var response = Result<object>.Error("Too many login attempts. Please wait a moment and try again.");
            await context.HttpContext.Response.WriteAsync(JsonSerializer.Serialize(response), cancellationToken);
        };

        options.AddPolicy("AuthLoginPolicy", httpContext =>
        {
            var clientIp = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            return RateLimitPartition.GetFixedWindowLimiter(
                clientIp,
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 10,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                    AutoReplenishment = true
                });
        });
    });

    builder.Services.AddHealthChecks();
    builder.Services.AddControllers();
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(options =>
    {
        options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "Bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Enter JWT Bearer token."
        });

        options.AddSecurityRequirement(new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference
                    {
                        Type = ReferenceType.SecurityScheme,
                        Id = "Bearer"
                    }
                },
                Array.Empty<string>()
            }
        });
    });

    var app = builder.Build();

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }
    else
    {
        app.UseHttpsRedirection();
    }

    app.UseStaticFiles();
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new PhysicalFileProvider(uploadRootPath),
        RequestPath = "/uploads"
    });
    app.UseRateLimiter();
    app.UseAuthentication();
    app.UseAuthorization();
    app.MapControllers();
    app.MapHealthChecks("/health").AllowAnonymous();

    Log.Information("[Admin_Api] Main => API started.");
    app.Run();
    Log.Information("[Admin_Api] Main => API stopped.");
}
catch (Exception exception)
{
    Log.Fatal(exception, "[Admin_Api] Main => API terminated unexpectedly.");
}
finally
{
    Log.CloseAndFlush();
}
