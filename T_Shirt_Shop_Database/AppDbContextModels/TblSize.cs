using System;
using System.Collections.Generic;

namespace T_Shirt_Shop_Database.AppDbContextModels;

public partial class TblSize
{
    public int SizeId { get; set; }

    public string SizeName { get; set; } = null!;

    public bool IsDeleted { get; set; }

    public DateTime? DeletedAt { get; set; }

    public int? DeletedBy { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public virtual TblUser? DeletedByNavigation { get; set; }

    public virtual ICollection<TblProductVariant> TblProductVariants { get; set; } = new List<TblProductVariant>();
}
