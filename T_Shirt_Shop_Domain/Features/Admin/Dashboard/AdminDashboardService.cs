using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using T_Shirt_Shop_Database.AppDbContextModels;
using T_Shirt_Shop_Model.Features.Auth;
using T_Shirt_Shop_Shared;

namespace T_Shirt_Shop_Domain.Features.Admin.Dashboard;

public interface IAdminDashboardService
{
    Task<Result<GetAdminDashboardResponseModel>> GetSummaryAsync(CancellationToken cancellationToken = default);
}

public sealed class AdminDashboardService : IAdminDashboardService
{
    private const int DefaultTrendDays = 7;

    private readonly AppDbContext _database;
    private readonly ILogger<AdminDashboardService> _logger;

    public AdminDashboardService(AppDbContext database, ILogger<AdminDashboardService> logger)
    {
        _database = database;
        _logger = logger;
    }

    public async Task<Result<GetAdminDashboardResponseModel>> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("[T_Shirt_Shop_Domain] GetSummaryAsync => Loading admin dashboard summary.");

            var summaryRecords = await _database.Database
                .SqlQuery<DashboardSummaryRecord>($"EXEC dbo.sp_GetAdminDashboardSummary")
                .ToListAsync(cancellationToken);

            var trendRecords = await _database.Database
                .SqlQuery<DashboardTrendRecord>($"EXEC dbo.sp_GetAdminDashboardDailyTrends @Days = {DefaultTrendDays}")
                .ToListAsync(cancellationToken);

            var summary = summaryRecords.FirstOrDefault();
            var trends = trendRecords
                .Select(item => new DashboardDailyTrendModel
                {
                    Date = item.TrendDate,
                    Label = item.TrendDate.ToString("MMM dd", CultureInfo.InvariantCulture),
                    UserCount = item.UserCount,
                    OrderCount = item.OrderCount
                })
                .ToList();

            var response = new GetAdminDashboardResponseModel
            {
                TotalOrders = summary?.TotalOrders ?? 0,
                TotalUsers = summary?.TotalUsers ?? 0,
                TotalRevenue = summary?.TotalRevenue ?? 0m,
                DailyTrends = trends,
                LoadedAt = DateTime.UtcNow
            };

            return Result<GetAdminDashboardResponseModel>.Success(response);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[T_Shirt_Shop_Domain] GetSummaryAsync => Failed to load dashboard summary.");
            return Result<GetAdminDashboardResponseModel>.SystemError("Could not load dashboard summary.");
        }
    }

    private sealed class DashboardSummaryRecord
    {
        public int TotalOrders { get; set; }
        public int TotalUsers { get; set; }
        public decimal TotalRevenue { get; set; }
    }

    private sealed class DashboardTrendRecord
    {
        public DateTime TrendDate { get; set; }
        public int UserCount { get; set; }
        public int OrderCount { get; set; }
    }
}
