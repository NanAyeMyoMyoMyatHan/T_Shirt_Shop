using T_Shirt_Shop_Domain.Features.Admin.Order;
using T_Shirt_Shop_Model.Features.Orders;
using Xunit;

namespace T_Shirt_Shop_Domain_Test;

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
}
