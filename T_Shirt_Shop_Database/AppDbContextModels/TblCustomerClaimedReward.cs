using System;

namespace T_Shirt_Shop_Database.AppDbContextModels;

public partial class TblCustomerClaimedReward
{
    public int CustomerClaimedRewardId { get; set; }

    public int UserId { get; set; }

    public string RewardId { get; set; } = null!;

    public string RewardName { get; set; } = null!;

    public string? RewardDescription { get; set; }

    public decimal PointCost { get; set; }

    public string RewardType { get; set; } = null!;

    public decimal? DiscountPercent { get; set; }

    public decimal? DiscountAmount { get; set; }

    public string ReferenceId { get; set; } = null!;

    public bool IsUsed { get; set; }

    public int? UsedOrderId { get; set; }

    public DateTime ClaimedAt { get; set; }

    public DateTime? UsedAt { get; set; }

    public virtual TblOrder? UsedOrder { get; set; }

    public virtual TblUser User { get; set; } = null!;
}
