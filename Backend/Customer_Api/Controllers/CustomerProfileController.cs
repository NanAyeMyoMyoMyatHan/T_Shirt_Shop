using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Customer_Domain.Features.Customer.Profile;
using Customer_Model.Features.Profile;
using T_Shirt_Shop_Shared;

namespace Customer_Api.Controllers;

[ApiController]
[Authorize]
[Route("api/profile")]
public sealed class CustomerProfileController : ControllerBase
{
    private readonly ICustomerProfileService _profileService;

    public CustomerProfileController(ICustomerProfileService profileService)
    {
        _profileService = profileService;
    }

    [HttpGet("addresses")]
    public async Task<IActionResult> GetAddresses(
        [FromQuery] GetCustomerAddressesRequestModel request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetAuthenticatedUserId();
        if (userId <= 0)
        {
            return Unauthorized(Result<GetCustomerAddressesResponseModel>.UnauthorizedError("Please sign in to view addresses."));
        }

        var result = await _profileService.GetAddressesAsync(userId, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPost("addresses")]
    public async Task<IActionResult> SaveAddress(
        [FromBody] SaveCustomerAddressRequestModel request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetAuthenticatedUserId();
        if (userId <= 0)
        {
            return Unauthorized(Result<SaveCustomerAddressResponseModel>.UnauthorizedError("Please sign in to save addresses."));
        }

        var result = await _profileService.SaveAddressAsync(userId, request, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpDelete("addresses/{addressId:int}")]
    public async Task<IActionResult> DeleteAddress(
        [FromRoute] int addressId,
        [FromQuery] DeleteCustomerAddressRequestModel request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetAuthenticatedUserId();
        if (userId <= 0)
        {
            return Unauthorized(Result<DeleteCustomerAddressResponseModel>.UnauthorizedError("Please sign in to delete addresses."));
        }

        var result = await _profileService.DeleteAddressAsync(userId, addressId, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpGet("loyalty")]
    public async Task<IActionResult> GetLoyalty(
        [FromQuery] GetCustomerLoyaltyRequestModel request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetAuthenticatedUserId();
        if (userId <= 0)
        {
            return Unauthorized(Result<GetCustomerLoyaltyResponseModel>.UnauthorizedError("Please sign in to view loyalty points."));
        }

        var result = await _profileService.GetLoyaltyAsync(userId, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpGet("rewards")]
    public async Task<IActionResult> GetRewards(
        [FromQuery] GetCustomerRewardsRequestModel request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetAuthenticatedUserId();
        if (userId <= 0)
        {
            return Unauthorized(Result<GetCustomerRewardsResponseModel>.UnauthorizedError("Please sign in to view rewards."));
        }

        var result = await _profileService.GetRewardsAsync(userId, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPost("rewards/claim")]
    public async Task<IActionResult> ClaimReward(
        [FromBody] ClaimCustomerRewardRequestModel request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetAuthenticatedUserId();
        if (userId <= 0)
        {
            return Unauthorized(Result<ClaimCustomerRewardResponseModel>.UnauthorizedError("Please sign in to claim rewards."));
        }

        var result = await _profileService.ClaimRewardAsync(userId, request, cancellationToken);
        return this.ToActionResult(result);
    }

    [AllowAnonymous]
    [HttpPost("contact")]
    public async Task<IActionResult> SubmitContactFeedback(
        [FromBody] SubmitContactFeedbackRequestModel request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetAuthenticatedUserId();
        var result = await _profileService.SubmitContactFeedbackAsync(
            userId > 0 ? userId : null,
            request,
            cancellationToken);
        return this.ToActionResult(result);
    }
}
