USE [TShirtShopDB];
GO
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

CREATE OR ALTER PROCEDURE dbo.sp_GetTopBestSellingProducts
    @TopCount INT = 4
AS
BEGIN
    SET NOCOUNT ON;

    IF @TopCount IS NULL OR @TopCount < 1
        SET @TopCount = 4;
    IF @TopCount > 20
        SET @TopCount = 20;

    SELECT TOP (@TopCount)
        p.ProductId,
        CAST(SUM(oi.Quantity) AS INT) AS TotalSoldQuantity
    FROM dbo.tblProduct p
    INNER JOIN dbo.tblProductVariant v
        ON v.ProductId = p.ProductId
       AND v.IsDeleted = 0
    INNER JOIN dbo.tblOrderItem oi
        ON oi.VariantId = v.VariantId
    INNER JOIN dbo.tblOrder o
        ON o.OrderId = oi.OrderId
       AND o.OrderStatus <> N'Cancelled'
    WHERE p.IsActive = 1
      AND p.IsDeleted = 0
      AND p.IsArchived = 0
    GROUP BY p.ProductId
    ORDER BY
        SUM(oi.Quantity) DESC,
        MAX(o.CreatedAt) DESC,
        p.ProductId DESC;
END
GO
