using System;
using System.Collections.Generic;

namespace T_Shirt_Shop_Database.AppDbContextModels;

public partial class TblOrderItem
{
    public int OrderItemId { get; set; }

    public int OrderId { get; set; }

    public int VariantId { get; set; }

    public string ProductName { get; set; } = null!;

    public string SizeName { get; set; } = null!;

    public string ColorName { get; set; } = null!;

    public decimal UnitPrice { get; set; }

    public int Quantity { get; set; }

    public decimal? Subtotal { get; set; }

    public string? ProductCode { get; set; }

    public string? Sku { get; set; }

    public virtual TblOrder Order { get; set; } = null!;

    public virtual TblProductVariant Variant { get; set; } = null!;
}
