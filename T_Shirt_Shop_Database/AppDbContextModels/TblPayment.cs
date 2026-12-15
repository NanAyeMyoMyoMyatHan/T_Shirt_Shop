using System;
using System.Collections.Generic;

namespace T_Shirt_Shop_Database.AppDbContextModels;

public partial class TblPayment
{
    public int PaymentId { get; set; }

    public int OrderId { get; set; }

    public string PaymentMethod { get; set; } = null!;

    public decimal Amount { get; set; }

    public string? TransactionReference { get; set; }

    public string? ScreenshotUrl { get; set; }

    public string PaymentStatus { get; set; } = null!;

    public DateTime? PaidAt { get; set; }

    public int? VerifiedBy { get; set; }

    public DateTime? VerifiedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public virtual TblOrder Order { get; set; } = null!;

    public virtual TblUser? VerifiedByNavigation { get; set; }
}
