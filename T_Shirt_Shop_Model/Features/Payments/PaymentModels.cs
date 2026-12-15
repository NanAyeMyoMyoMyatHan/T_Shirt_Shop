namespace T_Shirt_Shop_Model.Features.Payments;

public sealed class CreatePaymentRequestModel
{
    public int OrderId { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string? TransactionReference { get; set; }
    public string? ScreenshotUrl { get; set; }
}

public sealed class GetPaymentRequestModel
{
    public int PaymentId { get; set; }
}

public class PaymentResponseModel
{
    public int PaymentId { get; set; }
    public int OrderId { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string? TransactionReference { get; set; }
    public string? ScreenshotUrl { get; set; }
    public string PaymentStatus { get; set; } = string.Empty;
    public DateTime? PaidAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class CreatePaymentResponseModel : PaymentResponseModel { }
public sealed class GetPaymentResponseModel : PaymentResponseModel { }


