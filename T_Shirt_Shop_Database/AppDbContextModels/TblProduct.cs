using System;
using System.Collections.Generic;

namespace T_Shirt_Shop_Database.AppDbContextModels;

public partial class TblProduct
{
    public int ProductId { get; set; }

    public string ProductName { get; set; } = null!;

    public string? Description { get; set; }

    public decimal BasePrice { get; set; }

    public bool IsActive { get; set; }

    public bool IsDeleted { get; set; }

    public DateTime? DeletedAt { get; set; }

    public int? DeletedBy { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public string? ProductCode { get; set; }

    public bool IsArchived { get; set; }

    public DateTime? ArchivedAt { get; set; }

    public int? ArchivedBy { get; set; }

    public int? CategoryId { get; set; }

    public virtual TblCategory? Category { get; set; }

    public virtual TblUser? ArchivedByNavigation { get; set; }

    public virtual TblUser? DeletedByNavigation { get; set; }

    public virtual ICollection<TblProductImage> TblProductImages { get; set; } = new List<TblProductImage>();

    public virtual ICollection<TblProductVariant> TblProductVariants { get; set; } = new List<TblProductVariant>();

    public virtual ICollection<TblStockMovement> TblStockMovements { get; set; } = new List<TblStockMovement>();
}
