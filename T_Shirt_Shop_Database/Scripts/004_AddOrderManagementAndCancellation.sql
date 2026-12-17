USE [TShirtShopDB];
GO
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

-- 1. tblOrder: add CancelReason, CancelledAt, CancelledBy, OrderSource, and Notes
IF COL_LENGTH(N'dbo.tblOrder', N'CancelReason') IS NULL
BEGIN
    ALTER TABLE dbo.tblOrder ADD CancelReason NVARCHAR(500) NULL;
END
GO

IF COL_LENGTH(N'dbo.tblOrder', N'CancelledAt') IS NULL
BEGIN
    ALTER TABLE dbo.tblOrder ADD CancelledAt DATETIME2 NULL;
END
GO

IF COL_LENGTH(N'dbo.tblOrder', N'CancelledBy') IS NULL
BEGIN
    ALTER TABLE dbo.tblOrder ADD CancelledBy INT NULL;
END
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.foreign_keys
    WHERE name = N'FK_Orders_CancelledBy'
      AND parent_object_id = OBJECT_ID(N'dbo.tblOrder')
)
BEGIN
    ALTER TABLE dbo.tblOrder
        ADD CONSTRAINT FK_Orders_CancelledBy FOREIGN KEY (CancelledBy) REFERENCES dbo.tblUser (UserId);
END
GO

IF COL_LENGTH(N'dbo.tblOrder', N'OrderSource') IS NULL
BEGIN
    ALTER TABLE dbo.tblOrder
        ADD OrderSource NVARCHAR(20) NOT NULL CONSTRAINT DF_Orders_OrderSource DEFAULT (N'Online');
END
GO

IF COL_LENGTH(N'dbo.tblOrder', N'Notes') IS NULL
BEGIN
    ALTER TABLE dbo.tblOrder ADD Notes NVARCHAR(500) NULL;
END
GO

-- 2. Stored Procedure: Order Summary Counts
CREATE OR ALTER PROCEDURE dbo.sp_GetOrderSummaryCounts
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        COUNT(1) AS TotalOrders,
        ISNULL(SUM(CASE WHEN OrderStatus = N'Pending' THEN 1 ELSE 0 END), 0) AS PendingOrders,
        ISNULL(SUM(CASE WHEN OrderStatus IN (N'Confirmed', N'Processing', N'Shipped') THEN 1 ELSE 0 END), 0) AS InDeliveryOrders,
        ISNULL(SUM(CASE WHEN OrderStatus = N'Delivered' THEN 1 ELSE 0 END), 0) AS DeliveredOrders,
        ISNULL(SUM(CASE WHEN OrderStatus = N'Cancelled' THEN 1 ELSE 0 END), 0) AS CancelledOrders
    FROM dbo.tblOrder;
END
GO

-- 3. Stored Procedure: Orders Paged List (avoids EF Core LINQ joins)
CREATE OR ALTER PROCEDURE dbo.sp_GetOrdersPagedList
    @SearchTerm NVARCHAR(150) = NULL,
    @StatusFilter NVARCHAR(30) = NULL,
    @PageNo INT = 1,
    @PageSize INT = 10
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Offset INT = (CASE WHEN @PageNo < 1 THEN 0 ELSE (@PageNo - 1) * @PageSize END);
    DECLARE @Search NVARCHAR(150) = NULLIF(LTRIM(RTRIM(@SearchTerm)), N'');
    DECLARE @Filter NVARCHAR(30) = NULLIF(LTRIM(RTRIM(@StatusFilter)), N'');

    ;WITH OrderRows AS
    (
        SELECT
            o.OrderId,
            o.OrderNumber,
            o.UserId,
            u.FullName AS CustomerName,
            u.Email AS CustomerEmail,
            o.ShippingRecipientName,
            o.ShippingPhoneNumber,
            o.TotalAmount,
            o.OrderStatus,
            o.OrderSource,
            o.CancelReason,
            o.CancelledAt,
            cu.FullName AS CancelledByName,
            o.CreatedAt,
            o.UpdatedAt,
            (
                SELECT ISNULL(SUM(oi.Quantity), 0)
                FROM dbo.tblOrderItem oi
                WHERE oi.OrderId = o.OrderId
            ) AS TotalItems,
            (
                SELECT TOP (1) p.PaymentMethod
                FROM dbo.tblPayment p
                WHERE p.OrderId = o.OrderId
                ORDER BY p.PaymentId DESC
            ) AS PaymentMethod,
            (
                SELECT TOP (1) p.PaymentStatus
                FROM dbo.tblPayment p
                WHERE p.OrderId = o.OrderId
                ORDER BY p.PaymentId DESC
            ) AS PaymentStatus
        FROM dbo.tblOrder o
        INNER JOIN dbo.tblUser u ON u.UserId = o.UserId
        LEFT JOIN dbo.tblUser cu ON cu.UserId = o.CancelledBy
        WHERE (
            @Search IS NULL
            OR o.OrderNumber LIKE N'%' + @Search + N'%'
            OR o.ShippingRecipientName LIKE N'%' + @Search + N'%'
            OR o.ShippingPhoneNumber LIKE N'%' + @Search + N'%'
            OR u.FullName LIKE N'%' + @Search + N'%'
        )
        AND (
            @Filter IS NULL
            OR @Filter = N'All'
            OR (@Filter = N'ToDeliver' AND o.OrderStatus IN (N'Confirmed', N'Processing', N'Shipped'))
            OR o.OrderStatus = @Filter
        )
    )
    SELECT
        OrderId,
        OrderNumber,
        UserId,
        CustomerName,
        CustomerEmail,
        ShippingRecipientName,
        ShippingPhoneNumber,
        TotalAmount,
        OrderStatus,
        OrderSource,
        CancelReason,
        CancelledAt,
        CancelledByName,
        CreatedAt,
        UpdatedAt,
        TotalItems,
        PaymentMethod,
        PaymentStatus,
        COUNT(1) OVER() AS TotalCount
    FROM OrderRows
    ORDER BY CreatedAt DESC, OrderId DESC
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

-- 4. Stored Procedure: Order Detail Header
CREATE OR ALTER PROCEDURE dbo.sp_GetOrderDetailHeaderById
    @OrderId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1)
        o.OrderId,
        o.OrderNumber,
        o.UserId,
        u.FullName AS CustomerName,
        u.Email AS CustomerEmail,
        u.Phone AS CustomerPhone,
        o.AddressId,
        o.ShippingRecipientName,
        o.ShippingPhoneNumber,
        o.ShippingAddress,
        o.TotalAmount,
        o.OrderStatus,
        o.OrderSource,
        o.Notes,
        o.CancelReason,
        o.CancelledAt,
        cu.FullName AS CancelledByName,
        o.CreatedAt,
        o.UpdatedAt,
        (
            SELECT TOP (1) p.PaymentMethod
            FROM dbo.tblPayment p
            WHERE p.OrderId = o.OrderId
            ORDER BY p.PaymentId DESC
        ) AS PaymentMethod,
        (
            SELECT TOP (1) p.PaymentStatus
            FROM dbo.tblPayment p
            WHERE p.OrderId = o.OrderId
            ORDER BY p.PaymentId DESC
        ) AS PaymentStatus
    FROM dbo.tblOrder o
    INNER JOIN dbo.tblUser u ON u.UserId = o.UserId
    LEFT JOIN dbo.tblUser cu ON cu.UserId = o.CancelledBy
    WHERE o.OrderId = @OrderId;
END
GO

-- 5. Stored Procedure: Orderable Active Variants for Phone-Call Create Order
CREATE OR ALTER PROCEDURE dbo.sp_GetOrderableVariants
    @SearchTerm NVARCHAR(150) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Search NVARCHAR(150) = NULLIF(LTRIM(RTRIM(@SearchTerm)), N'');

    SELECT
        v.VariantId,
        v.ProductId,
        p.ProductName,
        p.ProductCode,
        v.SKU AS Sku,
        c.ColorName,
        c.ColorCode,
        s.SizeName,
        v.Price,
        v.StockQuantity,
        v.ReservedQuantity,
        (v.StockQuantity - v.ReservedQuantity) AS AvailableQuantity
    FROM dbo.tblProductVariant v
    INNER JOIN dbo.tblProduct p ON p.ProductId = v.ProductId
    INNER JOIN dbo.tblColor c ON c.ColorId = v.ColorId
    INNER JOIN dbo.tblSize s ON s.SizeId = v.SizeId
    WHERE v.IsDeleted = 0
      AND p.IsDeleted = 0
      AND p.IsActive = 1
      AND p.IsArchived = 0
      AND (v.StockQuantity - v.ReservedQuantity) > 0
      AND (
          @Search IS NULL
          OR p.ProductName LIKE N'%' + @Search + N'%'
          OR (p.ProductCode IS NOT NULL AND p.ProductCode LIKE N'%' + @Search + N'%')
          OR v.SKU LIKE N'%' + @Search + N'%'
      )
    ORDER BY p.ProductName ASC, c.ColorName ASC, s.SizeId ASC;
END
GO
