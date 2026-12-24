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
    private const long MaxProofBytes = 5 * 1024 * 1024;
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };

    private readonly ICustomerOrderService _orderService;
    private readonly IConfiguration _configuration;

    public CustomerOrdersController(ICustomerOrderService orderService, IConfiguration configuration)
    {
        _orderService = orderService;
        _configuration = configuration;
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

    [HttpPost("cancel")]
    public async Task<IActionResult> CancelOrder(
        [FromBody] CancelCustomerOrderRequestModel request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetAuthenticatedUserId();
        if (userId <= 0)
        {
            return Unauthorized(Result<CancelCustomerOrderResponseModel>.UnauthorizedError("Please sign in to cancel an order."));
        }

        var result = await _orderService.CancelOrderAsync(userId, request, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPost("upload-proof")]
    [RequestSizeLimit(MaxProofBytes)]
    public async Task<IActionResult> UploadPaymentProof(
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        var userId = User.GetAuthenticatedUserId();
        if (userId <= 0)
        {
            return Unauthorized(Result<UploadPaymentProofResponseModel>.UnauthorizedError("Please sign in to upload payment proof."));
        }

        if (file is null || file.Length <= 0)
        {
            return BadRequest(Result<UploadPaymentProofResponseModel>.ValidationError("Please choose a receipt screenshot image."));
        }

        if (file.Length > MaxProofBytes)
        {
            return BadRequest(Result<UploadPaymentProofResponseModel>.ValidationError("Receipt image must be 5 MB or smaller."));
        }

        var extension = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(extension) || !AllowedExtensions.Contains(extension))
        {
            return BadRequest(Result<UploadPaymentProofResponseModel>.ValidationError("Allowed image formats: JPG, JPEG, PNG, WEBP."));
        }

        var uploadRootPath = _configuration["FileStorage:RootPath"];
        if (string.IsNullOrWhiteSpace(uploadRootPath))
        {
            uploadRootPath = @"D:\T_Shirt_Shop_Uploads";
        }

        var paymentsFolder = Path.Combine(uploadRootPath, "payments");
        Directory.CreateDirectory(paymentsFolder);

        var fileName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var fullPath = Path.Combine(paymentsFolder, fileName);

        await using (var stream = new FileStream(fullPath, FileMode.Create))
        {
            await file.CopyToAsync(stream, cancellationToken);
        }

        return Ok(Result<UploadPaymentProofResponseModel>.Success(
            new UploadPaymentProofResponseModel
            {
                ScreenshotUrl = $"/uploads/payments/{fileName}"
            },
            "Payment receipt uploaded."));
    }
}
