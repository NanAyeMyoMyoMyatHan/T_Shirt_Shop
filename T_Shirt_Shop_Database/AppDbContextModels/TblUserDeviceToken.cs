using System;

namespace T_Shirt_Shop_Database.AppDbContextModels;

public partial class TblUserDeviceToken
{
    public int UserDeviceTokenId { get; set; }

    public int UserId { get; set; }

    public string DeviceToken { get; set; } = null!;

    public string DeviceType { get; set; } = "Web";

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual TblUser User { get; set; } = null!;
}
