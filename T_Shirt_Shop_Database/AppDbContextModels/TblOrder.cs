using System;
using System.Collections.Generic;

namespace T_Shirt_Shop_Database.AppDbContextModels;

public partial class TblOrder
{
    public int OrderId { get; set; }

    public int UserId { get; set; }

    public int? AddressId { get; set; }

    public string OrderNumber { get; set; } = null!;

    public string ShippingRecipientName { get; set; } = null!;

    public string ShippingPhoneNumber { get; set; } = null!;

    public string ShippingAddress { get; set; } = null!;

    public decimal TotalAmount { get; set; }

    public string OrderStatus { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public string? CancelReason { get; set; }

    public DateTime? CancelledAt { get; set; }

    public int? CancelledBy { get; set; }

    public string OrderSource { get; set; } = null!;

    public string? Notes { get; set; }

    public virtual TblUserAddress? Address { get; set; }

    public virtual TblUser? CancelledByNavigation { get; set; }

    public virtual ICollection<TblOrderItem> TblOrderItems { get; set; } = new List<TblOrderItem>();

    public virtual ICollection<TblPayment> TblPayments { get; set; } = new List<TblPayment>();

    public virtual ICollection<TblStockMovement> TblStockMovements { get; set; } = new List<TblStockMovement>();

    public virtual TblUser User { get; set; } = null!;
}
