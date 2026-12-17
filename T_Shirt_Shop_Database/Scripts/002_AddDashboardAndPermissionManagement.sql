USE [TShirtShopDB];
GO

-- Seed permission-management permissions for dynamic RBAC
;WITH SeedPermissionModule AS
(
    SELECT N'PERMISSION_VIEW' AS PermissionCode, N'View Role Permissions' AS PermissionName, N'Permissions' AS ModuleName
    UNION ALL
    SELECT N'PERMISSION_EDIT', N'Manage Role Permissions', N'Permissions'
)
INSERT INTO dbo.tblPermission (PermissionCode, PermissionName, ModuleName, IsActive)
SELECT s.PermissionCode, s.PermissionName, s.ModuleName, 1
FROM SeedPermissionModule s
WHERE NOT EXISTS (
    SELECT 1
    FROM dbo.tblPermission p
    WHERE p.PermissionCode = s.PermissionCode
);
GO

-- Ensure Admin role receives all active permissions including newly seeded ones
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

-- Stored Procedure: fetch Admin Dashboard summary metrics
CREATE OR ALTER PROCEDURE dbo.sp_GetAdminDashboardSummary
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        COUNT(1) AS TotalOrders
    FROM dbo.tblOrder;
END
GO

-- Stored Procedure: fetch all active permissions and whether each is assigned to the given role
CREATE OR ALTER PROCEDURE dbo.sp_GetPermissionsByRoleId
    @RoleId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        p.PermissionId,
        p.PermissionCode,
        p.PermissionName,
        p.ModuleName,
        CAST(CASE WHEN rp.RolePermissionId IS NOT NULL THEN 1 ELSE 0 END AS BIT) AS IsAssigned
    FROM dbo.tblPermission p
    LEFT JOIN dbo.tblRolePermission rp
        ON rp.PermissionId = p.PermissionId
       AND rp.RoleId = @RoleId
    WHERE p.IsActive = 1
    ORDER BY p.ModuleName, p.PermissionCode;
END
GO
