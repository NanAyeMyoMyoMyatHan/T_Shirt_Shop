using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using T_Shirt_Shop_Api.Authorization;
using T_Shirt_Shop_Domain.Features.Admin.Order;
using T_Shirt_Shop_Model.Features.Orders;

namespace T_Shirt_Shop_Api.Controllers;

[ApiController]
[Authorize]
[Route("api/admin/orders")]
public sealed class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;

    public OrdersController(IOrderService orderService)
    {
        _orderService = orderService;
    }

    [Permission("ORDER_VIEW")]
    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary(
        [FromQuery] GetOrderSummaryRequestModel request,
        CancellationToken cancellationToken)
    {
        var result = await _orderService.GetSummaryAsync(cancellationToken);
        return this.ToActionResult(result);
    }

    [Permission("ORDER_VIEW")]
    [HttpGet]
    public async Task<IActionResult> GetPagedList(
        [FromQuery] GetOrdersPagedListRequestModel request,
        CancellationToken cancellationToken)
    {
        var result = await _orderService.GetPagedListAsync(request, cancellationToken);
        return this.ToActionResult(result);
    }

    [Permission("ORDER_VIEW")]
    [HttpGet("detail")]
    public async Task<IActionResult> GetDetail(
        [FromQuery] GetOrderRequestModel request,
        CancellationToken cancellationToken)
    {
        var result = await _orderService.GetDetailAsync(request.OrderId, cancellationToken);
        return this.ToActionResult(result);
    }

    [Permission("ORDER_UPDATE", "ORDER_VIEW")]
    [HttpGet("customers")]
    public async Task<IActionResult> GetCustomers(
        [FromQuery] GetOrderCustomersRequestModel request,
        CancellationToken cancellationToken)
    {
        var result = await _orderService.GetCustomersAsync(request, cancellationToken);
        return this.ToActionResult(result);
    }

    [Permission("ORDER_UPDATE", "ORDER_VIEW")]
    [HttpGet("orderable-variants")]
    public async Task<IActionResult> GetOrderableVariants(
        [FromQuery] GetOrderableVariantsRequestModel request,
        CancellationToken cancellationToken)
    {
        var result = await _orderService.GetOrderableVariantsAsync(request, cancellationToken);
        return this.ToActionResult(result);
    }

    [Permission("ORDER_UPDATE")]
    [HttpPost]
    public async Task<IActionResult> CreatePhoneOrder(
        [FromBody] AdminCreatePhoneOrderRequestModel request,
        CancellationToken cancellationToken)
    {
        var actingUserId = User.GetAuthenticatedUserId();
        var result = await _orderService.CreatePhoneOrderAsync(request, actingUserId, cancellationToken);
        return this.ToActionResult(result);
    }

    [Permission("ORDER_UPDATE")]
    [HttpPut("status")]
    public async Task<IActionResult> UpdateStatus(
        [FromBody] UpdateOrderStatusRequestModel request,
        CancellationToken cancellationToken)
    {
        var actingUserId = User.GetAuthenticatedUserId();
        var result = await _orderService.UpdateStatusAsync(request, actingUserId, cancellationToken);
        return this.ToActionResult(result);
    }

    [Permission("ORDER_UPDATE")]
    [HttpPost("cancel")]
    public async Task<IActionResult> CancelOrder(
        [FromBody] CancelOrderRequestModel request,
        CancellationToken cancellationToken)
    {
        var actingUserId = User.GetAuthenticatedUserId();
        var result = await _orderService.CancelOrderAsync(request, actingUserId, cancellationToken);
        return this.ToActionResult(result);
    }
}
