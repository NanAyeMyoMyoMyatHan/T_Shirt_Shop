using Admin_Domain.Features.Admin.Loyalty;
using Admin_Domain.Features.Admin.Order;
using Admin_Model.Features.Orders;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Admin_Domain_Test;

public sealed class OrderManagementTests
{
    [Fact]
    public void OrderValidationPolicy_ValidatesPhoneOrderInputs()
    {
        var policy = new OrderValidationPolicy();

        Assert.False(policy.ValidateCreatePhoneOrder(new AdminCreatePhoneOrderRequestModel
        {
            ShippingRecipientName = "မောင်မောင်",
            ShippingPhoneNumber = "09123456789",
            ShippingAddress = "Yangon",
            PaymentMethod = "COD",
            Items = new[] { new CreateOrderItemRequestModel { VariantId = 1, Quantity = 1 } }
        }).IsSuccess);

        Assert.False(policy.ValidateCreatePhoneOrder(new AdminCreatePhoneOrderRequestModel
        {
            ShippingRecipientName = "Mg Mg",
            ShippingPhoneNumber = "09-123-456",
            ShippingAddress = "Yangon",
            PaymentMethod = "COD",
            Items = new[] { new CreateOrderItemRequestModel { VariantId = 1, Quantity = 1 } }
        }).IsSuccess);

        Assert.False(policy.ValidateCreatePhoneOrder(new AdminCreatePhoneOrderRequestModel
        {
            ShippingRecipientName = "Mg Mg",
            ShippingPhoneNumber = "09123456789",
            ShippingAddress = "Yangon",
            PaymentMethod = "MMQR",
            Items = new[] { new CreateOrderItemRequestModel { VariantId = 1, Quantity = 1 } }
        }).IsSuccess);

        Assert.False(policy.ValidateCreatePhoneOrder(new AdminCreatePhoneOrderRequestModel
        {
            ShippingRecipientName = "Mg Mg",
            ShippingPhoneNumber = "09123456789",
            ShippingAddress = "Yangon",
            PaymentMethod = "COD",
            Items = Array.Empty<CreateOrderItemRequestModel>()
        }).IsSuccess);

        Assert.True(policy.ValidateCreatePhoneOrder(new AdminCreatePhoneOrderRequestModel
        {
            ShippingRecipientName = "Mg Mg",
            ShippingPhoneNumber = "09123456789",
            ShippingAddress = "No. 12, Pyay Road, Yangon",
            PaymentMethod = "COD",
            Items = new[] { new CreateOrderItemRequestModel { VariantId = 1, Quantity = 2 } }
        }).IsSuccess);
    }

    [Fact]
    public void OrderValidationPolicy_ValidatesStatusAndCancelReason()
    {
        var policy = new OrderValidationPolicy();

        Assert.False(policy.ValidateStatusUpdate(new UpdateOrderStatusRequestModel
        {
            OrderId = 1,
            NewStatus = "Cancelled"
        }).IsSuccess);

        Assert.True(policy.ValidateStatusUpdate(new UpdateOrderStatusRequestModel
        {
            OrderId = 1,
            NewStatus = OrderStatuses.Shipped
        }).IsSuccess);

        Assert.False(policy.ValidateCancelOrder(new CancelOrderRequestModel
        {
            OrderId = 1,
            CancelReason = "   "
        }).IsSuccess);

        Assert.True(policy.ValidateCancelOrder(new CancelOrderRequestModel
        {
            OrderId = 1,
            CancelReason = "Customer requested cancellation via phone call."
        }).IsSuccess);
    }

    [Fact]
    public void LoyaltyPointService_ResolveEventKey_UsesFirstTimeRuleForFirstPurchaseAndRequiresOverMillionAfter()
    {
        var service = new LoyaltyPointService(
            database: null!,
            httpClientFactory: null!,
            Options.Create(new LoyaltyOptions
            {
                EventKey = "order_completed",
                FirstTimeEventKey = "First_Time",
                OrderCompletedMinimumAmount = 1_000_000m
            }),
            NullLogger<LoyaltyPointService>.Instance);

        // First-time purchase always uses First_Time regardless of order amount
        Assert.Equal("First_Time", service.ResolveEventKey(isFirstPurchase: true, orderAmount: 24_500m));
        Assert.Equal("First_Time", service.ResolveEventKey(isFirstPurchase: true, orderAmount: 1_500_000m));

        // Repeat purchases only apply order_completed when strictly over 1,000,000
        Assert.Null(service.ResolveEventKey(isFirstPurchase: false, orderAmount: 500_000m));
        Assert.Null(service.ResolveEventKey(isFirstPurchase: false, orderAmount: 1_000_000m));
        Assert.Equal("order_completed", service.ResolveEventKey(isFirstPurchase: false, orderAmount: 1_000_001m));
    }

    [Fact]
    public void LoyaltyPointService_ResolveEventKey_FallsBackToDefaultWhenFirstTimeKeyIsBlank()
    {
        var service = new LoyaltyPointService(
            database: null!,
            httpClientFactory: null!,
            Options.Create(new LoyaltyOptions
            {
                EventKey = "order_completed",
                FirstTimeEventKey = "   ",
                OrderCompletedMinimumAmount = 1_000_000m
            }),
            NullLogger<LoyaltyPointService>.Instance);

        Assert.Equal("order_completed", service.ResolveEventKey(isFirstPurchase: true, orderAmount: 50_000m));
        Assert.Null(service.ResolveEventKey(isFirstPurchase: false, orderAmount: 1_000_000m));
        Assert.Equal("order_completed", service.ResolveEventKey(isFirstPurchase: false, orderAmount: 1_200_000m));
    }
}
