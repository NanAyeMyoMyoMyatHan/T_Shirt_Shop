using Customer_Model.Features.Orders;
using T_Shirt_Shop_Shared;

namespace Customer_Domain.Features.Customer.Orders;

public sealed class CustomerOrderValidationPolicy
{
    private static readonly HashSet<string> CancellableStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Pending",
        "Confirmed",
        "Processing"
    };

    public static bool CanCustomerCancel(string? orderStatus)
    {
        return !string.IsNullOrWhiteSpace(orderStatus)
               && CancellableStatuses.Contains(orderStatus.Trim());
    }

    public Result<bool> ValidateCancelOrder(CancelCustomerOrderRequestModel? request)
    {
        try
        {
            if (request is null || request.OrderId <= 0)
            {
                return Result<bool>.ValidationError("Please choose a valid order to cancel.");
            }

            if (string.IsNullOrWhiteSpace(request.CancelReason))
            {
                return Result<bool>.ValidationError("Please tell us why you are cancelling this order.");
            }

            return Result<bool>.Success(true);
        }
        catch
        {
            return Result<bool>.SystemError("Could not validate cancellation request.");
        }
    }

    public Result<bool> ValidateCancellableStatus(string? orderStatus)
    {
        if (string.Equals(orderStatus, "Cancelled", StringComparison.OrdinalIgnoreCase))
        {
            return Result<bool>.ValidationError("This order has already been cancelled.");
        }

        if (string.Equals(orderStatus, "Shipped", StringComparison.OrdinalIgnoreCase))
        {
            return Result<bool>.ValidationError("Shipped orders can no longer be cancelled.");
        }

        if (string.Equals(orderStatus, "Delivered", StringComparison.OrdinalIgnoreCase))
        {
            return Result<bool>.ValidationError("Delivered orders cannot be cancelled.");
        }

        if (!CanCustomerCancel(orderStatus))
        {
            return Result<bool>.ValidationError("This order can no longer be cancelled.");
        }

        return Result<bool>.Success(true);
    }
}
