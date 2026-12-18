using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Admin_Api.Authorization;
using Admin_Domain.Features.Admin.Dashboard;
using Admin_Model.Features.Auth;

namespace Admin_Api.Controllers;

[ApiController]
[Authorize]
[Route("api/admin/dashboard")]
public sealed class AdminDashboardController : ControllerBase
{
    private readonly IAdminDashboardService _dashboardService;

    public AdminDashboardController(IAdminDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    [Permission("DASHBOARD_VIEW")]
    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary(
        [FromQuery] GetAdminDashboardRequestModel request,
        CancellationToken cancellationToken)
    {
        var result = await _dashboardService.GetSummaryAsync(cancellationToken);
        return this.ToActionResult(result);
    }
}
