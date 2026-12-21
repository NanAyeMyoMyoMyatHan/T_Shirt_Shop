using System;
using System.Collections.Generic;

namespace T_Shirt_Shop_Database.AppDbContextModels;

public partial class TblUser
{
    public int UserId { get; set; }

    public string FullName { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string PasswordHash { get; set; } = null!;

    public string? Phone { get; set; }

    public string Role { get; set; } = null!;

    public bool IsDeleted { get; set; }

    public DateTime? DeletedAt { get; set; }

    public int? DeletedBy { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public string? Username { get; set; }

    public bool IsActive { get; set; }

    public string? ProfileImageUrl { get; set; }

    public virtual TblUser? DeletedByNavigation { get; set; }

    public virtual ICollection<TblUser> InverseDeletedByNavigation { get; set; } = new List<TblUser>();

    public virtual TblRole RoleNavigation { get; set; } = null!;

    public virtual ICollection<TblCart> TblCartDeletedByNavigations { get; set; } = new List<TblCart>();

    public virtual ICollection<TblCartItem> TblCartItems { get; set; } = new List<TblCartItem>();

    public virtual ICollection<TblCategory> TblCategories { get; set; } = new List<TblCategory>();

    public virtual TblCart? TblCartUser { get; set; }

    public virtual ICollection<TblColor> TblColors { get; set; } = new List<TblColor>();

    public virtual TblCustomerLoyaltyPoint? TblCustomerLoyaltyPoint { get; set; }

    public virtual ICollection<TblOrder> TblOrderCancelledByNavigations { get; set; } = new List<TblOrder>();

    public virtual ICollection<TblOrder> TblOrderUsers { get; set; } = new List<TblOrder>();

    public virtual ICollection<TblPayment> TblPayments { get; set; } = new List<TblPayment>();

    public virtual ICollection<TblProduct> TblProductArchivedByNavigations { get; set; } = new List<TblProduct>();

    public virtual ICollection<TblProduct> TblProductDeletedByNavigations { get; set; } = new List<TblProduct>();

    public virtual ICollection<TblProductImage> TblProductImages { get; set; } = new List<TblProductImage>();

    public virtual ICollection<TblProductVariant> TblProductVariants { get; set; } = new List<TblProductVariant>();

    public virtual ICollection<TblRevokedToken> TblRevokedTokens { get; set; } = new List<TblRevokedToken>();

    public virtual ICollection<TblSize> TblSizes { get; set; } = new List<TblSize>();

    public virtual ICollection<TblStockMovement> TblStockMovements { get; set; } = new List<TblStockMovement>();

    public virtual ICollection<TblUserAddress> TblUserAddressDeletedByNavigations { get; set; } = new List<TblUserAddress>();

    public virtual TblUserAddress? TblUserAddressUser { get; set; }
}
