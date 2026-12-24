using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace T_Shirt_Shop_Database.AppDbContextModels;

public partial class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<TblCart> TblCarts { get; set; }

    public virtual DbSet<TblCartItem> TblCartItems { get; set; }

    public virtual DbSet<TblCategory> TblCategories { get; set; }

    public virtual DbSet<TblColor> TblColors { get; set; }

    public virtual DbSet<TblContactFeedback> TblContactFeedbacks { get; set; }

    public virtual DbSet<TblCustomerClaimedReward> TblCustomerClaimedRewards { get; set; }

    public virtual DbSet<TblCustomerLoyaltyPoint> TblCustomerLoyaltyPoints { get; set; }

    public virtual DbSet<TblOrder> TblOrders { get; set; }

    public virtual DbSet<TblOrderItem> TblOrderItems { get; set; }

    public virtual DbSet<TblPayment> TblPayments { get; set; }

    public virtual DbSet<TblPermission> TblPermissions { get; set; }

    public virtual DbSet<TblProduct> TblProducts { get; set; }

    public virtual DbSet<TblProductImage> TblProductImages { get; set; }

    public virtual DbSet<TblProductVariant> TblProductVariants { get; set; }

    public virtual DbSet<TblRevokedToken> TblRevokedTokens { get; set; }

    public virtual DbSet<TblRole> TblRoles { get; set; }

    public virtual DbSet<TblRolePermission> TblRolePermissions { get; set; }

    public virtual DbSet<TblSize> TblSizes { get; set; }

    public virtual DbSet<TblStockMovement> TblStockMovements { get; set; }

    public virtual DbSet<TblSystemSetting> TblSystemSettings { get; set; }

    public virtual DbSet<TblUser> TblUsers { get; set; }

    public virtual DbSet<TblUserAddress> TblUserAddresses { get; set; }

    public virtual DbSet<TblUserDeviceToken> TblUserDeviceTokens { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TblCart>(entity =>
        {
            entity.HasKey(e => e.CartId).HasName("PK__Carts__51BCD7B7D4E06E2A");

            entity.ToTable("tblCart");

            entity.HasIndex(e => e.UserId, "UX_Carts_User_Active")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.DeletedByNavigation).WithMany(p => p.TblCartDeletedByNavigations)
                .HasForeignKey(d => d.DeletedBy)
                .HasConstraintName("FK_Carts_DeletedBy");

            entity.HasOne(d => d.User).WithOne(p => p.TblCartUser)
                .HasForeignKey<TblCart>(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Carts_Users");
        });

        modelBuilder.Entity<TblCartItem>(entity =>
        {
            entity.HasKey(e => e.CartItemId).HasName("PK__CartItem__488B0B0A5EC852AD");

            entity.ToTable("tblCartItem");

            entity.HasIndex(e => new { e.CartId, e.VariantId }, "UX_CartItems_Cart_Variant_Active")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.Cart).WithMany(p => p.TblCartItems)
                .HasForeignKey(d => d.CartId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CartItems_Carts");

            entity.HasOne(d => d.DeletedByNavigation).WithMany(p => p.TblCartItems)
                .HasForeignKey(d => d.DeletedBy)
                .HasConstraintName("FK_CartItems_DeletedBy");

            entity.HasOne(d => d.Variant).WithMany(p => p.TblCartItems)
                .HasForeignKey(d => d.VariantId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CartItems_ProductVariants");
        });

        modelBuilder.Entity<TblCategory>(entity =>
        {
            entity.HasKey(e => e.CategoryId).HasName("PK_Categories");

            entity.ToTable("tblCategory");

            entity.HasIndex(e => e.CategoryName, "UX_Categories_Name_Active")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.CategoryName).HasMaxLength(100);
            entity.Property(e => e.Description).HasMaxLength(250);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");

            entity.HasOne(d => d.DeletedByNavigation).WithMany(p => p.TblCategories)
                .HasForeignKey(d => d.DeletedBy)
                .HasConstraintName("FK_Categories_DeletedBy");
        });

        modelBuilder.Entity<TblColor>(entity =>
        {
            entity.HasKey(e => e.ColorId).HasName("PK__Colors__8DA7674D66C8D1DC");

            entity.ToTable("tblColor");

            entity.HasIndex(e => e.ColorName, "UX_Colors_Name_Active")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.ColorCode).HasMaxLength(10);
            entity.Property(e => e.ColorName).HasMaxLength(50);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.DeletedByNavigation).WithMany(p => p.TblColors)
                .HasForeignKey(d => d.DeletedBy)
                .HasConstraintName("FK_Colors_DeletedBy");
        });

        modelBuilder.Entity<TblCustomerClaimedReward>(entity =>
        {
            entity.HasKey(e => e.CustomerClaimedRewardId);

            entity.ToTable("tblCustomerClaimedReward");

            entity.HasIndex(e => new { e.UserId, e.IsUsed }, "IX_tblCustomerClaimedReward_UserId_IsUsed");

            entity.Property(e => e.RewardId).HasMaxLength(100);
            entity.Property(e => e.RewardName).HasMaxLength(150);
            entity.Property(e => e.RewardDescription).HasMaxLength(300);
            entity.Property(e => e.PointCost).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.RewardType).HasMaxLength(50);
            entity.Property(e => e.DiscountPercent).HasColumnType("decimal(5, 2)");
            entity.Property(e => e.DiscountAmount).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.ReferenceId).HasMaxLength(100);
            entity.Property(e => e.ClaimedAt).HasDefaultValueSql("(sysutcdatetime())");

            entity.HasOne(d => d.User).WithMany()
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_tblCustomerClaimedReward_User");

            entity.HasOne(d => d.UsedOrder).WithMany()
                .HasForeignKey(d => d.UsedOrderId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_tblCustomerClaimedReward_Order");
        });

        modelBuilder.Entity<TblCustomerLoyaltyPoint>(entity =>
        {
            entity.HasKey(e => e.CustomerLoyaltyPointId).HasName("PK__tblCusto__19CBAC2E94129C0D");

            entity.ToTable("tblCustomerLoyaltyPoint");

            entity.HasIndex(e => e.UserId, "UX_tblCustomerLoyaltyPoint_UserId").IsUnique();

            entity.Property(e => e.AccountId).HasMaxLength(100);
            entity.Property(e => e.CurrentBalance).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.LifetimePoints).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("(sysutcdatetime())");

            entity.HasOne(d => d.User).WithOne(p => p.TblCustomerLoyaltyPoint)
                .HasForeignKey<TblCustomerLoyaltyPoint>(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_tblCustomerLoyaltyPoint_User");
        });

        modelBuilder.Entity<TblOrder>(entity =>
        {
            entity.HasKey(e => e.OrderId).HasName("PK__Orders__C3905BCFF28D9A74");

            entity.ToTable("tblOrder");

            entity.HasIndex(e => e.OrderStatus, "IX_Orders_OrderStatus");

            entity.HasIndex(e => e.UserId, "IX_Orders_UserId");

            entity.HasIndex(e => e.OrderNumber, "UQ_Orders_OrderNumber").IsUnique();

            entity.Property(e => e.CancelReason).HasMaxLength(500);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.Notes).HasMaxLength(500);
            entity.Property(e => e.OrderNumber).HasMaxLength(50);
            entity.Property(e => e.OrderSource)
                .HasMaxLength(20)
                .HasDefaultValue("Online");
            entity.Property(e => e.OrderStatus)
                .HasMaxLength(30)
                .HasDefaultValue("Pending");
            entity.Property(e => e.ShippingAddress).HasMaxLength(500);
            entity.Property(e => e.ShippingPhoneNumber).HasMaxLength(20);
            entity.Property(e => e.ShippingRecipientName).HasMaxLength(100);
            entity.Property(e => e.TotalAmount).HasColumnType("decimal(12, 2)");

            entity.HasOne(d => d.Address).WithMany(p => p.TblOrders)
                .HasForeignKey(d => d.AddressId)
                .HasConstraintName("FK_Orders_UserAddresses");

            entity.HasOne(d => d.CancelledByNavigation).WithMany(p => p.TblOrderCancelledByNavigations)
                .HasForeignKey(d => d.CancelledBy)
                .HasConstraintName("FK_Orders_CancelledBy");

            entity.HasOne(d => d.User).WithMany(p => p.TblOrderUsers)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Orders_Users");
        });

        modelBuilder.Entity<TblOrderItem>(entity =>
        {
            entity.HasKey(e => e.OrderItemId).HasName("PK__OrderIte__57ED06812BD815F3");

            entity.ToTable("tblOrderItem");

            entity.HasIndex(e => e.OrderId, "IX_OrderItems_OrderId");

            entity.HasIndex(e => e.VariantId, "IX_OrderItems_VariantId");

            entity.Property(e => e.ColorName).HasMaxLength(50);
            entity.Property(e => e.ProductCode).HasMaxLength(50);
            entity.Property(e => e.ProductName).HasMaxLength(150);
            entity.Property(e => e.SizeName).HasMaxLength(10);
            entity.Property(e => e.Sku).HasMaxLength(50);
            entity.Property(e => e.Subtotal)
                .HasComputedColumnSql("(CONVERT([decimal](12,2),[UnitPrice]*[Quantity]))", true)
                .HasColumnType("decimal(12, 2)");
            entity.Property(e => e.UnitPrice).HasColumnType("decimal(10, 2)");

            entity.HasOne(d => d.Order).WithMany(p => p.TblOrderItems)
                .HasForeignKey(d => d.OrderId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_OrderItems_Orders");

            entity.HasOne(d => d.Variant).WithMany(p => p.TblOrderItems)
                .HasForeignKey(d => d.VariantId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_OrderItems_ProductVariants");
        });

        modelBuilder.Entity<TblPayment>(entity =>
        {
            entity.HasKey(e => e.PaymentId).HasName("PK__Payments__9B556A382CBC1754");

            entity.ToTable("tblPayment");

            entity.HasIndex(e => e.OrderId, "IX_Payments_OrderId");

            entity.HasIndex(e => e.PaymentStatus, "IX_Payments_PaymentStatus");

            entity.Property(e => e.Amount).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.PaymentMethod).HasMaxLength(20);
            entity.Property(e => e.PaymentStatus)
                .HasMaxLength(30)
                .HasDefaultValue("Pending");
            entity.Property(e => e.ScreenshotUrl).HasMaxLength(500);
            entity.Property(e => e.TransactionReference).HasMaxLength(100);

            entity.HasOne(d => d.Order).WithMany(p => p.TblPayments)
                .HasForeignKey(d => d.OrderId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Payments_Orders");

            entity.HasOne(d => d.VerifiedByNavigation).WithMany(p => p.TblPayments)
                .HasForeignKey(d => d.VerifiedBy)
                .HasConstraintName("FK_Payments_VerifiedBy");
        });

        modelBuilder.Entity<TblPermission>(entity =>
        {
            entity.HasKey(e => e.PermissionId).HasName("PK_Permissions");

            entity.ToTable("tblPermission");

            entity.HasIndex(e => e.PermissionCode, "UQ_Permissions_PermissionCode").IsUnique();

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.ModuleName).HasMaxLength(50);
            entity.Property(e => e.PermissionCode).HasMaxLength(100);
            entity.Property(e => e.PermissionName).HasMaxLength(100);
        });

        modelBuilder.Entity<TblProduct>(entity =>
        {
            entity.HasKey(e => e.ProductId).HasName("PK__Products__B40CC6CD07625542");

            entity.ToTable("tblProduct");

            entity.HasIndex(e => e.ProductName, "IX_Products_ProductName").HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => e.ProductCode, "UX_Products_ProductCode_Active")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0) AND [ProductCode] IS NOT NULL)");

            entity.Property(e => e.BasePrice).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.ProductCode).HasMaxLength(50);
            entity.Property(e => e.ProductName).HasMaxLength(150);

            entity.HasOne(d => d.ArchivedByNavigation).WithMany(p => p.TblProductArchivedByNavigations)
                .HasForeignKey(d => d.ArchivedBy)
                .HasConstraintName("FK_Products_ArchivedBy");

            entity.HasOne(d => d.Category).WithMany(p => p.TblProducts)
                .HasForeignKey(d => d.CategoryId)
                .HasConstraintName("FK_Products_Categories");

            entity.HasOne(d => d.DeletedByNavigation).WithMany(p => p.TblProductDeletedByNavigations)
                .HasForeignKey(d => d.DeletedBy)
                .HasConstraintName("FK_Products_DeletedBy");
        });

        modelBuilder.Entity<TblProductImage>(entity =>
        {
            entity.HasKey(e => e.ImageId).HasName("PK__ProductI__7516F70C3AC62530");

            entity.ToTable("tblProductImage");

            entity.HasIndex(e => e.ProductId, "IX_ProductImages_ProductId").HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.ImageUrl).HasMaxLength(500);

            entity.HasOne(d => d.DeletedByNavigation).WithMany(p => p.TblProductImages)
                .HasForeignKey(d => d.DeletedBy)
                .HasConstraintName("FK_ProductImages_DeletedBy");

            entity.HasOne(d => d.Product).WithMany(p => p.TblProductImages)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ProductImages_Products");
        });

        modelBuilder.Entity<TblProductVariant>(entity =>
        {
            entity.HasKey(e => e.VariantId).HasName("PK__ProductV__0EA233840B0A84F5");

            entity.ToTable("tblProductVariant");

            entity.HasIndex(e => e.ProductId, "IX_ProductVariants_ProductId");

            entity.HasIndex(e => e.Sku, "UQ_ProductVariants_SKU").IsUnique();

            entity.HasIndex(e => new { e.ProductId, e.ColorId, e.SizeId }, "UX_ProductVariants_Combination_Active")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.Price).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
            entity.Property(e => e.Sku)
                .HasMaxLength(50)
                .HasColumnName("SKU");

            entity.HasOne(d => d.Color).WithMany(p => p.TblProductVariants)
                .HasForeignKey(d => d.ColorId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ProductVariants_Colors");

            entity.HasOne(d => d.DeletedByNavigation).WithMany(p => p.TblProductVariants)
                .HasForeignKey(d => d.DeletedBy)
                .HasConstraintName("FK_ProductVariants_DeletedBy");

            entity.HasOne(d => d.Product).WithMany(p => p.TblProductVariants)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ProductVariants_Products");

            entity.HasOne(d => d.Size).WithMany(p => p.TblProductVariants)
                .HasForeignKey(d => d.SizeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ProductVariants_Sizes");
        });

        modelBuilder.Entity<TblRevokedToken>(entity =>
        {
            entity.HasKey(e => e.RevokedTokenId).HasName("PK_RevokedTokens");

            entity.ToTable("tblRevokedToken");

            entity.HasIndex(e => e.ExpiresAt, "IX_RevokedTokens_ExpiresAt");

            entity.HasIndex(e => e.Jti, "UQ_RevokedTokens_Jti").IsUnique();

            entity.Property(e => e.Jti).HasMaxLength(100);
            entity.Property(e => e.RevokedAt).HasDefaultValueSql("(getutcdate())");

            entity.HasOne(d => d.User).WithMany(p => p.TblRevokedTokens)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_RevokedTokens_Users");
        });

        modelBuilder.Entity<TblRole>(entity =>
        {
            entity.HasKey(e => e.RoleId).HasName("PK_Roles");

            entity.ToTable("tblRole");

            entity.HasIndex(e => e.RoleName, "UQ_Roles_RoleName").IsUnique();

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");
            entity.Property(e => e.Description).HasMaxLength(255);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.RoleName).HasMaxLength(50);
        });

        modelBuilder.Entity<TblRolePermission>(entity =>
        {
            entity.HasKey(e => e.RolePermissionId).HasName("PK_RolePermissions");

            entity.ToTable("tblRolePermission");

            entity.HasIndex(e => new { e.RoleId, e.PermissionId }, "UQ_RolePermissions_Role_Permission").IsUnique();

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");

            entity.HasOne(d => d.Permission).WithMany(p => p.TblRolePermissions)
                .HasForeignKey(d => d.PermissionId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_RolePermissions_Permissions");

            entity.HasOne(d => d.Role).WithMany(p => p.TblRolePermissions)
                .HasForeignKey(d => d.RoleId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_RolePermissions_Roles");
        });

        modelBuilder.Entity<TblSize>(entity =>
        {
            entity.HasKey(e => e.SizeId).HasName("PK__Sizes__83BD097AE22DEF36");

            entity.ToTable("tblSize");

            entity.HasIndex(e => e.SizeName, "UX_Sizes_Name_Active")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.SizeName).HasMaxLength(10);

            entity.HasOne(d => d.DeletedByNavigation).WithMany(p => p.TblSizes)
                .HasForeignKey(d => d.DeletedBy)
                .HasConstraintName("FK_Sizes_DeletedBy");
        });

        modelBuilder.Entity<TblStockMovement>(entity =>
        {
            entity.HasKey(e => e.StockMovementId).HasName("PK_StockMovements");

            entity.ToTable("tblStockMovement");

            entity.HasIndex(e => e.CreatedAt, "IX_StockMovements_CreatedAt").IsDescending();

            entity.HasIndex(e => e.OrderId, "IX_StockMovements_OrderId");

            entity.HasIndex(e => e.ProductId, "IX_StockMovements_ProductId");

            entity.HasIndex(e => e.VariantId, "IX_StockMovements_VariantId");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");
            entity.Property(e => e.MovementType).HasMaxLength(50);
            entity.Property(e => e.Reason).HasMaxLength(255);

            entity.HasOne(d => d.Order).WithMany(p => p.TblStockMovements)
                .HasForeignKey(d => d.OrderId)
                .HasConstraintName("FK_StockMovements_Orders");

            entity.HasOne(d => d.PerformedByNavigation).WithMany(p => p.TblStockMovements)
                .HasForeignKey(d => d.PerformedBy)
                .HasConstraintName("FK_StockMovements_PerformedBy");

            entity.HasOne(d => d.Product).WithMany(p => p.TblStockMovements)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_StockMovements_Products");

            entity.HasOne(d => d.Variant).WithMany(p => p.TblStockMovements)
                .HasForeignKey(d => d.VariantId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_StockMovements_Variants");
        });

        modelBuilder.Entity<TblSystemSetting>(entity =>
        {
            entity.HasKey(e => e.SystemSettingId).HasName("PK__tblSyste__0191E9BDC73915FA");

            entity.ToTable("tblSystemSetting");

            entity.HasIndex(e => e.SettingKey, "UX_tblSystemSetting_SettingKey").IsUnique();

            entity.Property(e => e.Description).HasMaxLength(300);
            entity.Property(e => e.SettingKey).HasMaxLength(100);
            entity.Property(e => e.SettingValue).HasMaxLength(500);
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("(sysutcdatetime())");
        });

        modelBuilder.Entity<TblUser>(entity =>
        {
            entity.HasKey(e => e.UserId).HasName("PK__Users__1788CC4C32F9300B");

            entity.ToTable("tblUser");

            entity.HasIndex(e => e.Email, "UX_Users_Email_Active")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => e.Username, "UX_Users_Username_Active")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0) AND [Username] IS NOT NULL)");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.Email).HasMaxLength(150);
            entity.Property(e => e.FullName).HasMaxLength(100);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.PasswordHash).HasMaxLength(255);
            entity.Property(e => e.Phone).HasMaxLength(20);
            entity.Property(e => e.ProfileImageUrl).HasMaxLength(500);
            entity.Property(e => e.Role)
                .HasMaxLength(50)
                .HasDefaultValue("Customer");
            entity.Property(e => e.Username).HasMaxLength(50);

            entity.HasOne(d => d.DeletedByNavigation).WithMany(p => p.InverseDeletedByNavigation)
                .HasForeignKey(d => d.DeletedBy)
                .HasConstraintName("FK_Users_DeletedBy");

            entity.HasOne(d => d.RoleNavigation).WithMany(p => p.TblUsers)
                .HasPrincipalKey(p => p.RoleName)
                .HasForeignKey(d => d.Role)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Users_Roles");
        });

        modelBuilder.Entity<TblUserAddress>(entity =>
        {
            entity.HasKey(e => e.AddressId).HasName("PK__UserAddr__091C2AFB3EB1B37B");

            entity.ToTable("tblUserAddress");

            entity.HasIndex(e => e.UserId, "IX_UserAddresses_UserId").HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => e.UserId, "UX_UserAddresses_Default")
                .IsUnique()
                .HasFilter("([IsDefault]=(1) AND [IsDeleted]=(0))");

            entity.Property(e => e.AddressLabel)
                .HasMaxLength(30)
                .HasDefaultValue("Home");
            entity.Property(e => e.AddressLine).HasMaxLength(255);
            entity.Property(e => e.City).HasMaxLength(100);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.PhoneNumber).HasMaxLength(20);
            entity.Property(e => e.PostalCode).HasMaxLength(20);
            entity.Property(e => e.RecipientName).HasMaxLength(100);
            entity.Property(e => e.StateOrRegion).HasMaxLength(100);
            entity.Property(e => e.Township).HasMaxLength(100);

            entity.HasOne(d => d.DeletedByNavigation).WithMany(p => p.TblUserAddressDeletedByNavigations)
                .HasForeignKey(d => d.DeletedBy)
                .HasConstraintName("FK_UserAddresses_DeletedBy");

            entity.HasOne(d => d.User).WithOne(p => p.TblUserAddressUser)
                .HasForeignKey<TblUserAddress>(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_UserAddresses_Users");
        });

        modelBuilder.Entity<TblContactFeedback>(entity =>
        {
            entity.HasKey(e => e.FeedbackId).HasName("PK_tblContactFeedback");

            entity.ToTable("tblContactFeedback");

            entity.Property(e => e.FullName).HasMaxLength(120);
            entity.Property(e => e.Email).HasMaxLength(150);
            entity.Property(e => e.Subject).HasMaxLength(200);
            entity.Property(e => e.Message).HasMaxLength(2000);
            entity.Property(e => e.Status)
                .HasMaxLength(30)
                .HasDefaultValue("New");
            entity.Property(e => e.AdminNote).HasMaxLength(500);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");

            entity.HasOne(d => d.User).WithMany()
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK_tblContactFeedback_User");
        });

        modelBuilder.Entity<TblUserDeviceToken>(entity =>
        {
            entity.HasKey(e => e.UserDeviceTokenId).HasName("PK_tblUserDeviceToken");

            entity.ToTable("tblUserDeviceToken");

            entity.HasIndex(e => e.DeviceToken, "UX_tblUserDeviceToken_DeviceToken").IsUnique();

            entity.HasIndex(e => new { e.UserId, e.IsActive }, "IX_tblUserDeviceToken_UserId_IsActive");

            entity.Property(e => e.DeviceToken).HasMaxLength(500);
            entity.Property(e => e.DeviceType)
                .HasMaxLength(30)
                .HasDefaultValue("Web");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("(sysutcdatetime())");

            entity.HasOne(d => d.User).WithMany()
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_tblUserDeviceToken_User");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
