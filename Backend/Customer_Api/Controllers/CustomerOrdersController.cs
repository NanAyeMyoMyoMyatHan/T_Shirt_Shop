using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Customer_Domain.Features.Customer.Orders;
using Customer_Model.Features.Orders;
using T_Shirt_Shop_Shared;

namespace Customer_Api.Controllers;

[ApiController]
[Authorize]
[Route("api/orders")]
public sealed class CustomerOrdersController : ControllerBase
{
    private readonly ICustomerOrderService _orderService;

    public CustomerOrdersController(ICustomerOrderService orderService)
    {
        _orderService = orderService;
    }

    [HttpGet]
    public async Task<IActionResult> GetMyOrders(
        [FromQuery] GetCustomerOrdersRequestModel request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetAuthenticatedUserId();
        if (userId <= 0)
        {
            return Unauthorized(Result<GetCustomerOrdersResponseModel>.UnauthorizedError("Please sign in to view your orders."));
        }

        var result = await _orderService.GetMyOrdersAsync(userId, request, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpGet("{orderId:int}")]
    public async Task<IActionResult> GetOrderDetail(
        [FromRoute] int orderId,
        [FromQuery] GetCustomerOrderDetailRequestModel request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetAuthenticatedUserId();
        if (userId <= 0)
        {
            return Unauthorized(Result<GetCustomerOrderDetailResponseModel>.UnauthorizedError("Please sign in to view order details."));
        }

        var result = await _orderService.GetOrderDetailAsync(userId, orderId, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPost("place")]
    public async Task<IActionResult> PlaceOrder(
        [FromBody] PlaceOrderRequestModel request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetAuthenticatedUserId();
        if (userId <= 0)
        {
            return Unauthorized(Result<PlaceOrderResponseModel>.UnauthorizedError("Please sign in to place an order."));
        }

        var result = await _orderService.PlaceOrderAsync(userId, request, cancellationToken);
        return this.ToActionResult(result);
    }
}
