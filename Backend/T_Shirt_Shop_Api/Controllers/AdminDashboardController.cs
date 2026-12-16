using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using T_Shirt_Shop_Api.Authorization;
using T_Shirt_Shop_Domain.Features.Admin.Dashboard;
using T_Shirt_Shop_Model.Features.Auth;

namespace T_Shirt_Shop_Api.Controllers;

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
