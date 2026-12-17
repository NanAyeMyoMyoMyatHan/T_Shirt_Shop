using System.Net.Mail;
using System.Text.RegularExpressions;
using T_Shirt_Shop_Model.Features.Orders;
using T_Shirt_Shop_Shared;

namespace T_Shirt_Shop_Domain.Features.Admin.Order;

public sealed partial class OrderValidationPolicy
{
    [GeneratedRegex(@"^[A-Za-z\s.'-]+$")]
    private static partial Regex AllowedNamePattern();

    public Result<bool> ValidateCreatePhoneOrder(AdminCreatePhoneOrderRequestModel? request)
    {
        if (request is null)
        {
            return Result<bool>.ValidationError("Order details were not provided.");
        }

        var recipient = request.ShippingRecipientName?.Trim();
        if (string.IsNullOrWhiteSpace(recipient) || !AllowedNamePattern().IsMatch(recipient))
        {
            return Result<bool>.ValidationError("Recipient name is required and must contain English letters only.");
        }

        var phone = request.ShippingPhoneNumber?.Trim();
        if (string.IsNullOrWhiteSpace(phone) || !phone.All(char.IsDigit))
        {
            return Result<bool>.ValidationError("Phone number is required and must contain digits only.");
        }

        if (string.IsNullOrWhiteSpace(request.ShippingAddress))
        {
            return Result<bool>.ValidationError("Shipping address is required.");
        }

        if (!string.IsNullOrWhiteSpace(request.CustomerEmail) && !IsValidEmail(request.CustomerEmail.Trim()))
        {
            return Result<bool>.ValidationError("Enter a valid customer email address.");
        }

        var method = request.PaymentMethod?.Trim();
        if (!string.Equals(method, "COD", StringComparison.OrdinalIgnoreCase))
        {
            return Result<bool>.ValidationError("Phone-call orders only support COD (Cash on Delivery).");
        }

        if (request.Items is null || request.Items.Count == 0)
        {
            return Result<bool>.ValidationError("Add at least one product variant to the order.");
        }

        if (request.Items.Any(i => i.VariantId <= 0 || i.Quantity <= 0))
        {
            return Result<bool>.ValidationError("Every order item must have a valid variant and positive quantity.");
        }

        return Result<bool>.Success(true);
    }

    public Result<bool> ValidateStatusUpdate(UpdateOrderStatusRequestModel? request)
    {
        if (request is null || request.OrderId <= 0)
        {
            return Result<bool>.ValidationError("Order ID must be a positive number.");
        }

        if (string.IsNullOrWhiteSpace(request.NewStatus)
            || !OrderStatuses.UpdatableTargets.Contains(request.NewStatus.Trim(), StringComparer.OrdinalIgnoreCase))
        {
            return Result<bool>.ValidationError(
                "Select a valid target status (Pending, Confirmed, Processing, Shipped, or Delivered).");
        }

        return Result<bool>.Success(true);
    }

    public Result<bool> ValidateCancelOrder(CancelOrderRequestModel? request)
    {
        if (request is null || request.OrderId <= 0)
        {
            return Result<bool>.ValidationError("Order ID must be a positive number.");
        }

        if (string.IsNullOrWhiteSpace(request.CancelReason))
        {
            return Result<bool>.ValidationError("A cancellation reason is required to notify the customer.");
        }

        return Result<bool>.Success(true);
    }

    private static bool IsValidEmail(string email)
    {
        try
        {
            var address = new MailAddress(email);
            return string.Equals(address.Address, email, StringComparison.OrdinalIgnoreCase);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
