using Customer_Domain.Features.Customer.Orders;
using Customer_Model.Features.Orders;
using Xunit;

namespace Customer_Domain_Test;

public sealed class CustomerOrderTests
{
    [Fact]
    public void ValidateCancellableStatus_AllowsPreShippedStatusesAndBlocksShippedOrFinalStatuses()
    {
        var policy = new CustomerOrderValidationPolicy();

        Assert.True(policy.ValidateCancellableStatus("Pending").IsSuccess);
        Assert.True(policy.ValidateCancellableStatus("Confirmed").IsSuccess);
        Assert.True(policy.ValidateCancellableStatus("Processing").IsSuccess);

        Assert.False(policy.ValidateCancellableStatus("Shipped").IsSuccess);
        Assert.False(policy.ValidateCancellableStatus("Delivered").IsSuccess);
        Assert.False(policy.ValidateCancellableStatus("Cancelled").IsSuccess);
        Assert.False(policy.ValidateCancellableStatus("").IsSuccess);
    }

    [Fact]
    public void ValidateCancelOrder_RequiresValidOrderIdAndReason()
    {
        var policy = new CustomerOrderValidationPolicy();

        Assert.False(policy.ValidateCancelOrder(null).IsSuccess);
        Assert.False(policy.ValidateCancelOrder(new CancelCustomerOrderRequestModel
        {
            OrderId = 0,
            CancelReason = "Changed my mind"
        }).IsSuccess);
        Assert.False(policy.ValidateCancelOrder(new CancelCustomerOrderRequestModel
        {
            OrderId = 15,
            CancelReason = "   "
        }).IsSuccess);

        Assert.True(policy.ValidateCancelOrder(new CancelCustomerOrderRequestModel
        {
            OrderId = 15,
            CancelReason = "Ordered wrong size"
        }).IsSuccess);
    }
}
