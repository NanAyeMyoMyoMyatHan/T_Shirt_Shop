using System;
using System.Collections.Generic;

namespace T_Shirt_Shop_Database.AppDbContextModels;

public partial class TblProductVariant
{
    public int VariantId { get; set; }

    public int ProductId { get; set; }

    public int ColorId { get; set; }

    public int SizeId { get; set; }

    public string Sku { get; set; } = null!;

    public decimal Price { get; set; }

    public int StockQuantity { get; set; }

    public bool IsDeleted { get; set; }

    public DateTime? DeletedAt { get; set; }

    public int? DeletedBy { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public int ReservedQuantity { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public virtual TblColor Color { get; set; } = null!;

    public virtual TblUser? DeletedByNavigation { get; set; }

    public virtual TblProduct Product { get; set; } = null!;

    public virtual TblSize Size { get; set; } = null!;

    public virtual ICollection<TblCartItem> TblCartItems { get; set; } = new List<TblCartItem>();

    public virtual ICollection<TblOrderItem> TblOrderItems { get; set; } = new List<TblOrderItem>();

    public virtual ICollection<TblStockMovement> TblStockMovements { get; set; } = new List<TblStockMovement>();
}
