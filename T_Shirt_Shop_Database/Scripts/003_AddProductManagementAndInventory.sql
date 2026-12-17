USE [TShirtShopDB];
GO
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

-- 1. tblProduct: add ProductCode and Archive tracking columns
IF COL_LENGTH(N'dbo.tblProduct', N'ProductCode') IS NULL
BEGIN
    ALTER TABLE dbo.tblProduct ADD ProductCode NVARCHAR(50) NULL;
END
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE name = N'UX_Products_ProductCode_Active'
      AND object_id = OBJECT_ID(N'dbo.tblProduct')
)
BEGIN
    CREATE UNIQUE INDEX UX_Products_ProductCode_Active
        ON dbo.tblProduct (ProductCode)
        WHERE (IsDeleted = 0 AND ProductCode IS NOT NULL);
END
GO

IF COL_LENGTH(N'dbo.tblProduct', N'IsArchived') IS NULL
BEGIN
    ALTER TABLE dbo.tblProduct
        ADD IsArchived BIT NOT NULL CONSTRAINT DF_Products_IsArchived DEFAULT ((0));
END
GO

IF COL_LENGTH(N'dbo.tblProduct', N'ArchivedAt') IS NULL
BEGIN
    ALTER TABLE dbo.tblProduct ADD ArchivedAt DATETIME2 NULL;
END
GO

IF COL_LENGTH(N'dbo.tblProduct', N'ArchivedBy') IS NULL
BEGIN
    ALTER TABLE dbo.tblProduct ADD ArchivedBy INT NULL;
END
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.foreign_keys
    WHERE name = N'FK_Products_ArchivedBy'
      AND parent_object_id = OBJECT_ID(N'dbo.tblProduct')
)
BEGIN
    ALTER TABLE dbo.tblProduct
        ADD CONSTRAINT FK_Products_ArchivedBy FOREIGN KEY (ArchivedBy) REFERENCES dbo.tblUser (UserId);
END
GO

-- 2. tblOrderItem: preserve ProductCode and SKU historical snapshots
IF COL_LENGTH(N'dbo.tblOrderItem', N'ProductCode') IS NULL
BEGIN
    ALTER TABLE dbo.tblOrderItem ADD ProductCode NVARCHAR(50) NULL;
END
GO

IF COL_LENGTH(N'dbo.tblOrderItem', N'Sku') IS NULL
BEGIN
    ALTER TABLE dbo.tblOrderItem ADD Sku NVARCHAR(50) NULL;
END
GO

-- 3. tblProductVariant: add ReservedQuantity and RowVersion for safe order reservation & concurrency
IF COL_LENGTH(N'dbo.tblProductVariant', N'ReservedQuantity') IS NULL
BEGIN
    ALTER TABLE dbo.tblProductVariant
        ADD ReservedQuantity INT NOT NULL CONSTRAINT DF_ProductVariants_ReservedQuantity DEFAULT ((0));
END
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.check_constraints
    WHERE name = N'CK_ProductVariants_ReservedStock'
      AND parent_object_id = OBJECT_ID(N'dbo.tblProductVariant')
)
BEGIN
    ALTER TABLE dbo.tblProductVariant
        ADD CONSTRAINT CK_ProductVariants_ReservedStock CHECK (ReservedQuantity >= 0);
END
GO

IF COL_LENGTH(N'dbo.tblProductVariant', N'RowVersion') IS NULL
BEGIN
    ALTER TABLE dbo.tblProductVariant ADD RowVersion ROWVERSION NOT NULL;
END
GO

-- 4. tblStockMovement: track real stock adjustment and order movement history
IF OBJECT_ID(N'dbo.tblStockMovement', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.tblStockMovement
    (
        StockMovementId  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_StockMovements PRIMARY KEY,
        VariantId        INT               NOT NULL,
        ProductId        INT               NOT NULL,
        MovementType     NVARCHAR(50)      NOT NULL,
        PreviousQuantity INT               NOT NULL,
        QuantityChanged  INT               NOT NULL,
        NewQuantity      INT               NOT NULL,
        Reason           NVARCHAR(255)     NOT NULL,
        OrderId          INT               NULL,
        PerformedBy      INT               NULL,
        CreatedAt        DATETIME2         NOT NULL CONSTRAINT DF_StockMovements_CreatedAt DEFAULT (GETUTCDATE()),
        CONSTRAINT FK_StockMovements_Variants FOREIGN KEY (VariantId) REFERENCES dbo.tblProductVariant (VariantId),
        CONSTRAINT FK_StockMovements_Products FOREIGN KEY (ProductId) REFERENCES dbo.tblProduct (ProductId),
        CONSTRAINT FK_StockMovements_Orders FOREIGN KEY (OrderId) REFERENCES dbo.tblOrder (OrderId),
        CONSTRAINT FK_StockMovements_PerformedBy FOREIGN KEY (PerformedBy) REFERENCES dbo.tblUser (UserId)
    );

    CREATE INDEX IX_StockMovements_VariantId ON dbo.tblStockMovement (VariantId);
    CREATE INDEX IX_StockMovements_ProductId ON dbo.tblStockMovement (ProductId);
    CREATE INDEX IX_StockMovements_OrderId ON dbo.tblStockMovement (OrderId);
    CREATE INDEX IX_StockMovements_CreatedAt ON dbo.tblStockMovement (CreatedAt DESC);
END
GO

-- 5. Seed standard T-Shirt sizes if empty
;WITH DefaultSizes AS
(
    SELECT N'S' AS SizeName
    UNION ALL SELECT N'M'
    UNION ALL SELECT N'L'
    UNION ALL SELECT N'XL'
    UNION ALL SELECT N'XXL'
)
INSERT INTO dbo.tblSize (SizeName, IsDeleted)
SELECT d.SizeName, 0
FROM DefaultSizes d
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.tblSize s WHERE s.SizeName = d.SizeName AND s.IsDeleted = 0
);
GO

-- 6. Stored Procedure: Product List Summary
CREATE OR ALTER PROCEDURE dbo.sp_GetProductListSummary
    @LowStockThreshold INT = 5
AS
BEGIN
    SET NOCOUNT ON;

    ;WITH ProductStock AS
    (
        SELECT
            p.ProductId,
            p.IsActive,
            p.IsArchived,
            ISNULL(SUM(CASE WHEN v.IsDeleted = 0 THEN (v.StockQuantity - v.ReservedQuantity) ELSE 0 END), 0) AS AvailableStock
        FROM dbo.tblProduct p
        LEFT JOIN dbo.tblProductVariant v ON v.ProductId = p.ProductId AND v.IsDeleted = 0
        WHERE p.IsDeleted = 0
        GROUP BY p.ProductId, p.IsActive, p.IsArchived
    )
    SELECT
        COUNT(1) AS TotalProducts,
        ISNULL(SUM(CASE WHEN IsActive = 1 AND IsArchived = 0 THEN 1 ELSE 0 END), 0) AS ActiveProducts,
        ISNULL(SUM(CASE WHEN IsArchived = 0 AND AvailableStock > 0 AND AvailableStock <= @LowStockThreshold THEN 1 ELSE 0 END), 0) AS LowStockProducts,
        ISNULL(SUM(CASE WHEN IsArchived = 1 THEN 1 ELSE 0 END), 0) AS ArchivedProducts
    FROM ProductStock;
END
GO

-- 7. Stored Procedure: Product Catalog Paged List (avoids EF LINQ joins)
CREATE OR ALTER PROCEDURE dbo.sp_GetProductsPagedList
    @SearchTerm NVARCHAR(150) = NULL,
    @StatusFilter NVARCHAR(30) = NULL,
    @LowStockThreshold INT = 5,
    @PageNo INT = 1,
    @PageSize INT = 10
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Offset INT = (CASE WHEN @PageNo < 1 THEN 0 ELSE (@PageNo - 1) * @PageSize END);
    DECLARE @Search NVARCHAR(150) = NULLIF(LTRIM(RTRIM(@SearchTerm)), N'');
    DECLARE @Filter NVARCHAR(30) = NULLIF(LTRIM(RTRIM(@StatusFilter)), N'');

    ;WITH ProductMetrics AS
    (
        SELECT
            p.ProductId,
            p.ProductName,
            p.ProductCode,
            p.Description,
            p.BasePrice,
            p.IsActive,
            p.IsArchived,
            p.CreatedAt,
            p.UpdatedAt,
            (
                SELECT TOP (1) img.ImageUrl
                FROM dbo.tblProductImage img
                WHERE img.ProductId = p.ProductId AND img.IsDeleted = 0
                ORDER BY img.IsPrimary DESC, img.DisplayOrder ASC, img.ImageId ASC
            ) AS PrimaryImageUrl,
            COUNT(CASE WHEN v.IsDeleted = 0 THEN 1 END) AS VariantCount,
            ISNULL(SUM(CASE WHEN v.IsDeleted = 0 THEN v.StockQuantity ELSE 0 END), 0) AS TotalStock,
            ISNULL(SUM(CASE WHEN v.IsDeleted = 0 THEN v.ReservedQuantity ELSE 0 END), 0) AS TotalReserved,
            MIN(CASE WHEN v.IsDeleted = 0 THEN v.Price END) AS MinVariantPrice,
            MAX(CASE WHEN v.IsDeleted = 0 THEN v.Price END) AS MaxVariantPrice,
            CASE
                WHEN EXISTS (
                    SELECT 1
                    FROM dbo.tblProductVariant pv
                    INNER JOIN dbo.tblOrderItem oi ON oi.VariantId = pv.VariantId
                    WHERE pv.ProductId = p.ProductId
                ) THEN CAST(1 AS BIT)
                ELSE CAST(0 AS BIT)
            END AS HasOrderHistory
        FROM dbo.tblProduct p
        LEFT JOIN dbo.tblProductVariant v ON v.ProductId = p.ProductId AND v.IsDeleted = 0
        WHERE p.IsDeleted = 0
          AND (
              @Search IS NULL
              OR p.ProductName LIKE N'%' + @Search + N'%'
              OR (p.ProductCode IS NOT NULL AND p.ProductCode LIKE N'%' + @Search + N'%')
          )
        GROUP BY
            p.ProductId, p.ProductName, p.ProductCode, p.Description,
            p.BasePrice, p.IsActive, p.IsArchived, p.CreatedAt, p.UpdatedAt
    ),
    Filtered AS
    (
        SELECT *
        FROM ProductMetrics pm
        WHERE
            @Filter IS NULL
            OR @Filter = N'All'
            OR (@Filter = N'Active' AND pm.IsArchived = 0 AND pm.IsActive = 1)
            OR (@Filter = N'Inactive' AND pm.IsArchived = 0 AND pm.IsActive = 0)
            OR (@Filter = N'Archived' AND pm.IsArchived = 1)
            OR (@Filter = N'LowStock' AND pm.IsArchived = 0 AND (pm.TotalStock - pm.TotalReserved) > 0 AND (pm.TotalStock - pm.TotalReserved) <= @LowStockThreshold)
            OR (@Filter = N'OutOfStock' AND pm.IsArchived = 0 AND (pm.TotalStock - pm.TotalReserved) <= 0)
    )
    SELECT
        ProductId,
        ProductName,
        ProductCode,
        Description,
        BasePrice,
        IsActive,
        IsArchived,
        CreatedAt,
        UpdatedAt,
        PrimaryImageUrl,
        VariantCount,
        TotalStock,
        TotalReserved,
        MinVariantPrice,
        MaxVariantPrice,
        HasOrderHistory,
        COUNT(1) OVER() AS TotalCount
    FROM Filtered
    ORDER BY CreatedAt DESC, ProductId DESC
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

-- 8. Stored Procedure: Product Variants with Order & Cart reference flags
CREATE OR ALTER PROCEDURE dbo.sp_GetProductVariantsByProductId
    @ProductId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        v.VariantId,
        v.ProductId,
        v.ColorId,
        c.ColorName,
        c.ColorCode,
        v.SizeId,
        s.SizeName,
        v.SKU AS Sku,
        v.Price,
        v.StockQuantity,
        v.ReservedQuantity,
        (v.StockQuantity - v.ReservedQuantity) AS AvailableQuantity,
        v.CreatedAt,
        v.UpdatedAt,
        CASE WHEN EXISTS (SELECT 1 FROM dbo.tblOrderItem oi WHERE oi.VariantId = v.VariantId) THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS HasOrderHistory,
        CASE WHEN EXISTS (SELECT 1 FROM dbo.tblCartItem ci WHERE ci.VariantId = v.VariantId AND ci.IsDeleted = 0) THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS HasCartReferences
    FROM dbo.tblProductVariant v
    INNER JOIN dbo.tblColor c ON c.ColorId = v.ColorId
    INNER JOIN dbo.tblSize s ON s.SizeId = v.SizeId
    WHERE v.ProductId = @ProductId
      AND v.IsDeleted = 0
    ORDER BY c.ColorName ASC, s.SizeId ASC;
END
GO

-- 9. Stored Procedure: Product Order History
CREATE OR ALTER PROCEDURE dbo.sp_GetProductOrderHistory
    @ProductId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        o.OrderId,
        o.OrderNumber,
        o.CreatedAt AS OrderDate,
        o.OrderStatus,
        oi.OrderItemId,
        oi.VariantId,
        ISNULL(oi.Sku, v.SKU) AS Sku,
        oi.ProductName,
        oi.ProductCode,
        oi.ColorName,
        oi.SizeName,
        oi.Quantity,
        oi.UnitPrice,
        ISNULL(oi.Subtotal, oi.UnitPrice * oi.Quantity) AS Subtotal
    FROM dbo.tblOrderItem oi
    INNER JOIN dbo.tblOrder o ON o.OrderId = oi.OrderId
    INNER JOIN dbo.tblProductVariant v ON v.VariantId = oi.VariantId
    WHERE v.ProductId = @ProductId
    ORDER BY o.CreatedAt DESC, oi.OrderItemId DESC;
END
GO

-- 10. Stored Procedure: Inventory Paged List
CREATE OR ALTER PROCEDURE dbo.sp_GetInventoryPagedList
    @SearchTerm NVARCHAR(150) = NULL,
    @StockFilter NVARCHAR(30) = NULL,
    @LowStockThreshold INT = 5,
    @PageNo INT = 1,
    @PageSize INT = 10
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Offset INT = (CASE WHEN @PageNo < 1 THEN 0 ELSE (@PageNo - 1) * @PageSize END);
    DECLARE @Search NVARCHAR(150) = NULLIF(LTRIM(RTRIM(@SearchTerm)), N'');
    DECLARE @Filter NVARCHAR(30) = NULLIF(LTRIM(RTRIM(@StockFilter)), N'');

    ;WITH InventoryRows AS
    (
        SELECT
            v.VariantId,
            v.ProductId,
            p.ProductName,
            p.ProductCode,
            p.IsActive AS ProductIsActive,
            p.IsArchived AS ProductIsArchived,
            (
                SELECT TOP (1) img.ImageUrl
                FROM dbo.tblProductImage img
                WHERE img.ProductId = p.ProductId AND img.IsDeleted = 0
                ORDER BY img.IsPrimary DESC, img.DisplayOrder ASC, img.ImageId ASC
            ) AS PrimaryImageUrl,
            v.SKU AS Sku,
            v.ColorId,
            c.ColorName,
            c.ColorCode,
            v.SizeId,
            s.SizeName,
            v.StockQuantity,
            v.ReservedQuantity,
            (v.StockQuantity - v.ReservedQuantity) AS AvailableQuantity,
            ISNULL(v.UpdatedAt, v.CreatedAt) AS LastUpdated
        FROM dbo.tblProductVariant v
        INNER JOIN dbo.tblProduct p ON p.ProductId = v.ProductId
        INNER JOIN dbo.tblColor c ON c.ColorId = v.ColorId
        INNER JOIN dbo.tblSize s ON s.SizeId = v.SizeId
        WHERE v.IsDeleted = 0
          AND p.IsDeleted = 0
          AND (
              @Search IS NULL
              OR p.ProductName LIKE N'%' + @Search + N'%'
              OR (p.ProductCode IS NOT NULL AND p.ProductCode LIKE N'%' + @Search + N'%')
              OR v.SKU LIKE N'%' + @Search + N'%'
          )
    ),
    Filtered AS
    (
        SELECT *
        FROM InventoryRows ir
        WHERE
            @Filter IS NULL
            OR @Filter = N'All'
            OR (@Filter = N'InStock' AND ir.AvailableQuantity > @LowStockThreshold)
            OR (@Filter = N'LowStock' AND ir.AvailableQuantity > 0 AND ir.AvailableQuantity <= @LowStockThreshold)
            OR (@Filter = N'OutOfStock' AND ir.AvailableQuantity <= 0)
    )
    SELECT
        VariantId,
        ProductId,
        ProductName,
        ProductCode,
        ProductIsActive,
        ProductIsArchived,
        PrimaryImageUrl,
        Sku,
        ColorId,
        ColorName,
        ColorCode,
        SizeId,
        SizeName,
        StockQuantity,
        ReservedQuantity,
        AvailableQuantity,
        LastUpdated,
        COUNT(1) OVER() AS TotalCount
    FROM Filtered
    ORDER BY AvailableQuantity ASC, ProductName ASC, VariantId ASC
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

-- 11. Stored Procedure: Stock Movement History Paged List
CREATE OR ALTER PROCEDURE dbo.sp_GetStockMovementsPagedList
    @ProductId INT = NULL,
    @VariantId INT = NULL,
    @MovementType NVARCHAR(50) = NULL,
    @PageNo INT = 1,
    @PageSize INT = 10
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Offset INT = (CASE WHEN @PageNo < 1 THEN 0 ELSE (@PageNo - 1) * @PageSize END);
    DECLARE @TypeFilter NVARCHAR(50) = NULLIF(LTRIM(RTRIM(@MovementType)), N'');

    SELECT
        sm.StockMovementId,
        sm.VariantId,
        sm.ProductId,
        p.ProductName,
        p.ProductCode,
        v.SKU AS Sku,
        sm.MovementType,
        sm.PreviousQuantity,
        sm.QuantityChanged,
        sm.NewQuantity,
        sm.Reason,
        sm.OrderId,
        o.OrderNumber,
        sm.PerformedBy,
        u.FullName AS PerformedByName,
        sm.CreatedAt,
        COUNT(1) OVER() AS TotalCount
    FROM dbo.tblStockMovement sm
    INNER JOIN dbo.tblProduct p ON p.ProductId = sm.ProductId
    INNER JOIN dbo.tblProductVariant v ON v.VariantId = sm.VariantId
    LEFT JOIN dbo.tblOrder o ON o.OrderId = sm.OrderId
    LEFT JOIN dbo.tblUser u ON u.UserId = sm.PerformedBy
    WHERE (@ProductId IS NULL OR sm.ProductId = @ProductId)
      AND (@VariantId IS NULL OR sm.VariantId = @VariantId)
      AND (@TypeFilter IS NULL OR sm.MovementType = @TypeFilter)
    ORDER BY sm.CreatedAt DESC, sm.StockMovementId DESC
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO
