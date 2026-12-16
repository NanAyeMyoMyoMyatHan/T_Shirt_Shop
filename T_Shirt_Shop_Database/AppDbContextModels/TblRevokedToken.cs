using System;
using System.Collections.Generic;

namespace T_Shirt_Shop_Database.AppDbContextModels;

public partial class TblRevokedToken
{
    public int RevokedTokenId { get; set; }

    public string Jti { get; set; } = null!;

    public int UserId { get; set; }

    public DateTime ExpiresAt { get; set; }

    public DateTime RevokedAt { get; set; }

    public virtual TblUser User { get; set; } = null!;
}
