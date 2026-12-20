using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Customer_Domain.Features.Customer.Cart;
using Customer_Model.Features.Cart;
using T_Shirt_Shop_Shared;

namespace Customer_Api.Controllers;

[ApiController]
[Authorize]
[Route("api/cart")]
public sealed class CustomerCartController : ControllerBase
{
    private readonly ICustomerCartService _cartService;

    public CustomerCartController(ICustomerCartService cartService)
    {
        _cartService = cartService;
    }

    [HttpGet]
    public async Task<IActionResult> GetCart(
        [FromQuery] GetCartRequestModel request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetAuthenticatedUserId();
        if (userId <= 0)
        {
            return Unauthorized(Result<GetCartResponseModel>.UnauthorizedError("Please sign in to view your bag."));
        }

        var result = await _cartService.GetCartAsync(userId, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPost("add")]
    public async Task<IActionResult> AddToCart(
        [FromBody] AddToCartRequestModel request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetAuthenticatedUserId();
        if (userId <= 0)
        {
            return Unauthorized(Result<AddToCartResponseModel>.UnauthorizedError("Please sign in to add items to your bag."));
        }

        var result = await _cartService.AddToCartAsync(userId, request, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPut("update")]
    public async Task<IActionResult> UpdateCartItem(
        [FromBody] UpdateCartItemRequestModel request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetAuthenticatedUserId();
        if (userId <= 0)
        {
            return Unauthorized(Result<UpdateCartItemResponseModel>.UnauthorizedError("Please sign in to update your bag."));
        }

        var result = await _cartService.UpdateCartItemAsync(userId, request, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpDelete("remove/{cartItemId:int}")]
    public async Task<IActionResult> RemoveCartItem(
        [FromRoute] int cartItemId,
        [FromQuery] RemoveCartItemRequestModel request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetAuthenticatedUserId();
        if (userId <= 0)
        {
            return Unauthorized(Result<RemoveCartItemResponseModel>.UnauthorizedError("Please sign in to update your bag."));
        }

        var result = await _cartService.RemoveCartItemAsync(userId, cartItemId, cancellationToken);
        return this.ToActionResult(result);
    }
}
