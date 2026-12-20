using System;
using System.Collections.Generic;

namespace T_Shirt_Shop_Database.AppDbContextModels;

public partial class TblStockMovement
{
    public int StockMovementId { get; set; }

    public int VariantId { get; set; }

    public int ProductId { get; set; }

    public string MovementType { get; set; } = null!;

    public int PreviousQuantity { get; set; }

    public int QuantityChanged { get; set; }

    public int NewQuantity { get; set; }

    public string Reason { get; set; } = null!;

    public int? OrderId { get; set; }

    public int? PerformedBy { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual TblOrder? Order { get; set; }

    public virtual TblUser? PerformedByNavigation { get; set; }

    public virtual TblProduct Product { get; set; } = null!;

    public virtual TblProductVariant Variant { get; set; } = null!;
}
