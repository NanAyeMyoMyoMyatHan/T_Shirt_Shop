using System;
using System.Collections.Generic;

namespace T_Shirt_Shop_Database.AppDbContextModels;

public partial class TblCustomerLoyaltyPoint
{
    public int CustomerLoyaltyPointId { get; set; }

    public int UserId { get; set; }

    public string? AccountId { get; set; }

    public decimal CurrentBalance { get; set; }

    public decimal LifetimePoints { get; set; }

    public DateTime? LastSyncedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual TblUser User { get; set; } = null!;
}
