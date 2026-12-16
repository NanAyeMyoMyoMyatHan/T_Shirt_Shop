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

            var totalUsers = await _database.TblUsers.AsNoTracking().CountAsync(u => !u.IsDeleted, cancellationToken);
            var totalProducts = await _database.TblProducts.AsNoTracking().CountAsync(p => !p.IsDeleted, cancellationToken);
            var totalOrders = await _database.TblOrders.AsNoTracking().CountAsync(cancellationToken);
            var pendingPayments = await _database.TblPayments
                .AsNoTracking()
                .CountAsync(p => p.PaymentStatus == "Pending", cancellationToken);

            var response = new GetAdminDashboardResponseModel
            {
                TotalUsers = totalUsers,
                TotalProducts = totalProducts,
                TotalOrders = totalOrders,
                PendingPayments = pendingPayments,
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
}
