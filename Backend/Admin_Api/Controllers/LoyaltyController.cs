using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Admin_Api.Authorization;
using Admin_Domain.Features.Admin.Loyalty;
using Admin_Model.Features.Loyalty;

namespace Admin_Api.Controllers;

[ApiController]
[Authorize]
[Route("api/admin/loyalty")]
public sealed class LoyaltyController : ControllerBase
{
    private readonly ILoyaltyPointService _loyaltyPointService;

    public LoyaltyController(ILoyaltyPointService loyaltyPointService)
    {
        _loyaltyPointService = loyaltyPointService;
    }

    [Permission("LOYALTY_VIEW")]
    [HttpPost("settings")]
    public async Task<IActionResult> GetSettings(
        [FromBody] GetLoyaltySettingsRequestModel request,
        CancellationToken cancellationToken)
    {
        var result = await _loyaltyPointService.GetSettingsAsync(cancellationToken);
        return this.ToActionResult(result);
    }

    [Permission("LOYALTY_MANAGE")]
    [HttpPost("toggle")]
    public async Task<IActionResult> ToggleSystemStatus(
        [FromBody] UpdateLoyaltyStatusRequestModel request,
        CancellationToken cancellationToken)
    {
        var actingUserId = User.GetAuthenticatedUserId();
        var result = await _loyaltyPointService.UpdateSystemStatusAsync(request, actingUserId, cancellationToken);
        return this.ToActionResult(result);
    }

    [Permission("LOYALTY_VIEW")]
    [HttpPost("customers")]
    public async Task<IActionResult> GetCustomerPoints(
        [FromBody] GetCustomerLoyaltyPointsRequestModel request,
        CancellationToken cancellationToken)
    {
        var result = await _loyaltyPointService.GetCustomerPointsPagedListAsync(request, cancellationToken);
        return this.ToActionResult(result);
    }

    [Permission("LOYALTY_VIEW")]
    [HttpPost("customers/lookup")]
    public async Task<IActionResult> LookupCustomerBalance(
        [FromBody] LookupCustomerBalanceRequestModel request,
        CancellationToken cancellationToken)
    {
        var result = await _loyaltyPointService.LookupBalanceAsync(request, cancellationToken);
        return this.ToActionResult(result);
    }

    [Permission("LOYALTY_VIEW")]
    [HttpPost("rewards/active")]
    public async Task<IActionResult> GetActiveRewards(
        [FromBody] GetActiveRewardsRequestModel request,
        CancellationToken cancellationToken)
    {
        var result = await _loyaltyPointService.GetActiveRewardsAsync(cancellationToken);
        return this.ToActionResult(result);
    }

    [Permission("LOYALTY_MANAGE")]
    [HttpPost("rewards/claim")]
    public async Task<IActionResult> ClaimReward(
        [FromBody] ClaimLoyaltyRewardRequestModel request,
        CancellationToken cancellationToken)
    {
        var result = await _loyaltyPointService.ClaimRewardAsync(request, cancellationToken);
        return this.ToActionResult(result);
    }
}
