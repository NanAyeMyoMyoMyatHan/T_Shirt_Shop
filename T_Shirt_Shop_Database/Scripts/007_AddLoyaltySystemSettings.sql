USE [TShirtShopDB];
GO
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

IF OBJECT_ID(N'dbo.tblSystemSetting', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.tblSystemSetting
    (
        SystemSettingId INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        SettingKey NVARCHAR(100) NOT NULL,
        SettingValue NVARCHAR(500) NOT NULL,
        Description NVARCHAR(300) NULL,
        UpdatedAt DATETIME2 NOT NULL CONSTRAINT DF_tblSystemSetting_UpdatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy INT NULL
    );

    CREATE UNIQUE INDEX UX_tblSystemSetting_SettingKey
        ON dbo.tblSystemSetting (SettingKey);
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.tblSystemSetting WHERE SettingKey = N'Loyalty:IsEnabled')
BEGIN
    INSERT INTO dbo.tblSystemSetting (SettingKey, SettingValue, Description, UpdatedAt)
    VALUES (N'Loyalty:IsEnabled', N'true', N'Controls whether the third-party loyalty point system is enabled.', SYSUTCDATETIME());
END
GO

IF OBJECT_ID(N'dbo.tblCustomerLoyaltyPoint', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.tblCustomerLoyaltyPoint
    (
        CustomerLoyaltyPointId INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        UserId INT NOT NULL,
        AccountId NVARCHAR(100) NULL,
        CurrentBalance DECIMAL(18,2) NOT NULL CONSTRAINT DF_tblCustomerLoyaltyPoint_CurrentBalance DEFAULT (0),
        LifetimePoints DECIMAL(18,2) NOT NULL CONSTRAINT DF_tblCustomerLoyaltyPoint_LifetimePoints DEFAULT (0),
        LastSyncedAt DATETIME2 NULL,
        UpdatedAt DATETIME2 NOT NULL CONSTRAINT DF_tblCustomerLoyaltyPoint_UpdatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_tblCustomerLoyaltyPoint_User FOREIGN KEY (UserId) REFERENCES dbo.tblUser (UserId)
    );

    CREATE UNIQUE INDEX UX_tblCustomerLoyaltyPoint_UserId
        ON dbo.tblCustomerLoyaltyPoint (UserId);
END
GO

;WITH SeedLoyaltyPermissions AS
(
    SELECT N'LOYALTY_VIEW' AS PermissionCode, N'View Loyalty Points & Rewards' AS PermissionName, N'Loyalty' AS ModuleName
    UNION ALL
    SELECT N'LOYALTY_MANAGE', N'Manage Loyalty System & Claim Rewards', N'Loyalty'
)
INSERT INTO dbo.tblPermission (PermissionCode, PermissionName, ModuleName, IsActive)
SELECT s.PermissionCode, s.PermissionName, s.ModuleName, 1
FROM SeedLoyaltyPermissions s
WHERE NOT EXISTS (
    SELECT 1
    FROM dbo.tblPermission p
    WHERE p.PermissionCode = s.PermissionCode
);
GO

DECLARE @AdminRoleId INT = (SELECT RoleId FROM dbo.tblRole WHERE RoleName = N'Admin' AND IsDeleted = 0);
IF @AdminRoleId IS NOT NULL
BEGIN
    INSERT INTO dbo.tblRolePermission (RoleId, PermissionId)
    SELECT @AdminRoleId, p.PermissionId
    FROM dbo.tblPermission p
    WHERE p.IsActive = 1
      AND NOT EXISTS (
          SELECT 1
          FROM dbo.tblRolePermission rp
          WHERE rp.RoleId = @AdminRoleId
            AND rp.PermissionId = p.PermissionId
      );
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_GetCustomerLoyaltyPointsPagedList
    @SearchTerm NVARCHAR(150) = NULL,
    @PageNo INT = 1,
    @PageSize INT = 10
AS
BEGIN
    SET NOCOUNT ON;

    IF @PageNo < 1 SET @PageNo = 1;
    IF @PageSize < 1 SET @PageSize = 10;

    DECLARE @Offset INT = (@PageNo - 1) * @PageSize;

    ;WITH FilteredCustomers AS
    (
        SELECT
            u.UserId,
            u.FullName,
            u.Email,
            u.Phone,
            lp.AccountId,
            ISNULL(lp.CurrentBalance, 0) AS CurrentBalance,
            ISNULL(lp.LifetimePoints, 0) AS LifetimePoints,
            lp.LastSyncedAt,
            COUNT(1) OVER() AS TotalCount
        FROM dbo.tblUser u
        LEFT JOIN dbo.tblCustomerLoyaltyPoint lp ON lp.UserId = u.UserId
        WHERE u.IsDeleted = 0
          AND u.Role = N'Customer'
          AND (
              @SearchTerm IS NULL
              OR u.FullName LIKE N'%' + @SearchTerm + N'%'
              OR u.Email LIKE N'%' + @SearchTerm + N'%'
              OR u.Phone LIKE N'%' + @SearchTerm + N'%'
              OR CAST(u.UserId AS NVARCHAR(20)) = @SearchTerm
          )
    )
    SELECT
        UserId,
        FullName,
        Email,
        Phone,
        AccountId,
        CurrentBalance,
        LifetimePoints,
        LastSyncedAt,
        TotalCount
    FROM FilteredCustomers
    ORDER BY CurrentBalance DESC, UserId DESC
    OFFSET @Offset ROWS
    FETCH NEXT @PageSize ROWS ONLY;
END
GO
