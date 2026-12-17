USE [TShirtShopDB];
GO
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

-- Update Dashboard summary SP to include TotalOrders and TotalUsers
CREATE OR ALTER PROCEDURE dbo.sp_GetAdminDashboardSummary
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        (SELECT COUNT(1) FROM dbo.tblOrder) AS TotalOrders,
        (SELECT COUNT(1) FROM dbo.tblUser WHERE IsDeleted = 0) AS TotalUsers,
        (SELECT ISNULL(SUM(TotalAmount), 0) FROM dbo.tblOrder WHERE OrderStatus <> N'Cancelled') AS TotalRevenue;
END
GO

-- Daily trend SP for User Increase (Column Chart) and Orders (Line Chart)
CREATE OR ALTER PROCEDURE dbo.sp_GetAdminDashboardDailyTrends
    @Days INT = 7
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @EffectiveDays INT = CASE WHEN @Days IS NULL OR @Days < 1 THEN 7 WHEN @Days > 30 THEN 30 ELSE @Days END;
    DECLARE @EndDate DATE = CAST(GETUTCDATE() AS DATE);
    DECLARE @StartDate DATE = DATEADD(DAY, -(@EffectiveDays - 1), @EndDate);

    ;WITH DateSeries AS
    (
        SELECT @StartDate AS TrendDate
        UNION ALL
        SELECT DATEADD(DAY, 1, TrendDate)
        FROM DateSeries
        WHERE TrendDate < @EndDate
    ),
    UserCounts AS
    (
        SELECT CAST(CreatedAt AS DATE) AS CreatedDate, COUNT(1) AS Cnt
        FROM dbo.tblUser
        WHERE IsDeleted = 0
          AND CAST(CreatedAt AS DATE) BETWEEN @StartDate AND @EndDate
        GROUP BY CAST(CreatedAt AS DATE)
    ),
    OrderCounts AS
    (
        SELECT CAST(CreatedAt AS DATE) AS CreatedDate, COUNT(1) AS Cnt
        FROM dbo.tblOrder
        WHERE CAST(CreatedAt AS DATE) BETWEEN @StartDate AND @EndDate
        GROUP BY CAST(CreatedAt AS DATE)
    )
    SELECT
        ds.TrendDate,
        ISNULL(uc.Cnt, 0) AS UserCount,
        ISNULL(oc.Cnt, 0) AS OrderCount
    FROM DateSeries ds
    LEFT JOIN UserCounts uc ON uc.CreatedDate = ds.TrendDate
    LEFT JOIN OrderCounts oc ON oc.CreatedDate = ds.TrendDate
    ORDER BY ds.TrendDate ASC
    OPTION (MAXRECURSION 31);
END
GO
