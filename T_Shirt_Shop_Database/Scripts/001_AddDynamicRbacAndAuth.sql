USE [TShirtShopDB];
GO

IF OBJECT_ID(N'dbo.tblRole', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.tblRole
    (
        RoleId        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Roles PRIMARY KEY,
        RoleName      NVARCHAR(50)      NOT NULL,
        Description   NVARCHAR(255)     NULL,
        IsAdminAccess BIT               NOT NULL CONSTRAINT DF_Roles_IsAdminAccess DEFAULT ((0)),
        IsActive      BIT               NOT NULL CONSTRAINT DF_Roles_IsActive DEFAULT ((1)),
        IsDeleted     BIT               NOT NULL CONSTRAINT DF_Roles_IsDeleted DEFAULT ((0)),
        CreatedAt     DATETIME2         NOT NULL CONSTRAINT DF_Roles_CreatedAt DEFAULT (GETUTCDATE()),
        UpdatedAt     DATETIME2         NULL,
        CONSTRAINT UQ_Roles_RoleName UNIQUE (RoleName)
    );
END
GO

IF OBJECT_ID(N'dbo.tblPermission', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.tblPermission
    (
        PermissionId   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Permissions PRIMARY KEY,
        PermissionCode NVARCHAR(100)     NOT NULL,
        PermissionName NVARCHAR(100)     NOT NULL,
        ModuleName     NVARCHAR(50)      NOT NULL,
        IsActive       BIT               NOT NULL CONSTRAINT DF_Permissions_IsActive DEFAULT ((1)),
        CreatedAt      DATETIME2         NOT NULL CONSTRAINT DF_Permissions_CreatedAt DEFAULT (GETUTCDATE()),
        CONSTRAINT UQ_Permissions_PermissionCode UNIQUE (PermissionCode)
    );
END
GO

IF OBJECT_ID(N'dbo.tblRolePermission', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.tblRolePermission
    (
        RolePermissionId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_RolePermissions PRIMARY KEY,
        RoleId           INT               NOT NULL,
        PermissionId     INT               NOT NULL,
        CreatedAt        DATETIME2         NOT NULL CONSTRAINT DF_RolePermissions_CreatedAt DEFAULT (GETUTCDATE()),
        CONSTRAINT FK_RolePermissions_Roles FOREIGN KEY (RoleId) REFERENCES dbo.tblRole (RoleId),
        CONSTRAINT FK_RolePermissions_Permissions FOREIGN KEY (PermissionId) REFERENCES dbo.tblPermission (PermissionId),
        CONSTRAINT UQ_RolePermissions_Role_Permission UNIQUE (RoleId, PermissionId)
    );
END
GO

IF OBJECT_ID(N'dbo.tblRevokedToken', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.tblRevokedToken
    (
        RevokedTokenId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_RevokedTokens PRIMARY KEY,
        Jti            NVARCHAR(100)     NOT NULL,
        UserId         INT               NOT NULL,
        ExpiresAt      DATETIME2         NOT NULL,
        RevokedAt      DATETIME2         NOT NULL CONSTRAINT DF_RevokedTokens_RevokedAt DEFAULT (GETUTCDATE()),
        CONSTRAINT UQ_RevokedTokens_Jti UNIQUE (Jti),
        CONSTRAINT FK_RevokedTokens_Users FOREIGN KEY (UserId) REFERENCES dbo.tblUser (UserId)
    );

    CREATE INDEX IX_RevokedTokens_ExpiresAt ON dbo.tblRevokedToken (ExpiresAt);
END
GO

-- Seed default roles before adding FK on tblUser.Role
IF NOT EXISTS (SELECT 1 FROM dbo.tblRole WHERE RoleName = N'Customer')
BEGIN
    INSERT INTO dbo.tblRole (RoleName, Description, IsAdminAccess, IsActive, IsDeleted)
    VALUES (N'Customer', N'Standard storefront customer', 0, 1, 0);
END

IF NOT EXISTS (SELECT 1 FROM dbo.tblRole WHERE RoleName = N'Admin')
BEGIN
    INSERT INTO dbo.tblRole (RoleName, Description, IsAdminAccess, IsActive, IsDeleted)
    VALUES (N'Admin', N'Full system administrator', 1, 1, 0);
END

IF NOT EXISTS (SELECT 1 FROM dbo.tblRole WHERE RoleName = N'Staff')
BEGIN
    INSERT INTO dbo.tblRole (RoleName, Description, IsAdminAccess, IsActive, IsDeleted)
    VALUES (N'Staff', N'Store operations staff with scoped permissions', 1, 1, 0);
END
GO

-- Update tblUser: add Username, IsActive, widen Role to nvarchar(50), and replace hardcoded CHECK constraint with FK to tblRole(RoleName)
IF COL_LENGTH(N'dbo.tblUser', N'Username') IS NULL
BEGIN
    ALTER TABLE dbo.tblUser ADD Username NVARCHAR(50) NULL;
END
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE name = N'UX_Users_Username_Active'
      AND object_id = OBJECT_ID(N'dbo.tblUser')
)
BEGIN
    CREATE UNIQUE INDEX UX_Users_Username_Active
        ON dbo.tblUser (Username)
        WHERE (IsDeleted = 0 AND Username IS NOT NULL);
END
GO

IF COL_LENGTH(N'dbo.tblUser', N'IsActive') IS NULL
BEGIN
    ALTER TABLE dbo.tblUser
        ADD IsActive BIT NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT ((1));
END
GO

IF EXISTS (
    SELECT 1
    FROM sys.check_constraints
    WHERE name = N'CK_Users_Role'
      AND parent_object_id = OBJECT_ID(N'dbo.tblUser')
)
BEGIN
    ALTER TABLE dbo.tblUser DROP CONSTRAINT CK_Users_Role;
END
GO

IF EXISTS (
    SELECT 1
    FROM sys.columns
    WHERE object_id = OBJECT_ID(N'dbo.tblUser')
      AND name = N'Role'
      AND max_length < 100
)
BEGIN
    -- Drop default constraint temporarily if needed, alter column, re-add default
    DECLARE @DefaultName NVARCHAR(128);
    SELECT @DefaultName = dc.name
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c ON dc.parent_object_id = c.object_id AND dc.parent_column_id = c.column_id
    WHERE dc.parent_object_id = OBJECT_ID(N'dbo.tblUser') AND c.name = N'Role';

    IF @DefaultName IS NOT NULL
    BEGIN
        EXEC(N'ALTER TABLE dbo.tblUser DROP CONSTRAINT [' + @DefaultName + N']');
    END

    ALTER TABLE dbo.tblUser ALTER COLUMN Role NVARCHAR(50) NOT NULL;
    ALTER TABLE dbo.tblUser ADD CONSTRAINT DF_Users_Role DEFAULT (N'Customer') FOR Role;
END
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.foreign_keys
    WHERE name = N'FK_Users_Roles'
      AND parent_object_id = OBJECT_ID(N'dbo.tblUser')
)
BEGIN
    ALTER TABLE dbo.tblUser
        ADD CONSTRAINT FK_Users_Roles FOREIGN KEY (Role) REFERENCES dbo.tblRole (RoleName);
END
GO

-- Seed permissions
;WITH SeedPermissions AS
(
    SELECT N'DASHBOARD_VIEW' AS PermissionCode, N'View Dashboard' AS PermissionName, N'Dashboard' AS ModuleName
    UNION ALL SELECT N'PRODUCT_VIEW',   N'View Products',   N'Products'
    UNION ALL SELECT N'PRODUCT_CREATE', N'Create Products', N'Products'
    UNION ALL SELECT N'PRODUCT_EDIT',   N'Edit Products',   N'Products'
    UNION ALL SELECT N'PRODUCT_DELETE', N'Delete Products', N'Products'
    UNION ALL SELECT N'INVENTORY_VIEW', N'View Inventory',  N'Inventory'
    UNION ALL SELECT N'INVENTORY_EDIT', N'Edit Inventory',  N'Inventory'
    UNION ALL SELECT N'ORDER_VIEW',     N'View Orders',     N'Orders'
    UNION ALL SELECT N'ORDER_UPDATE',   N'Update Orders',   N'Orders'
    UNION ALL SELECT N'PAYMENT_VIEW',   N'View Payments',   N'Payments'
    UNION ALL SELECT N'PAYMENT_VERIFY', N'Verify Payments', N'Payments'
    UNION ALL SELECT N'CUSTOMER_VIEW',  N'View Customers',  N'Customers'
    UNION ALL SELECT N'REPORT_VIEW',    N'View Reports',    N'Reports'
    UNION ALL SELECT N'USER_VIEW',      N'View Users',      N'Users'
    UNION ALL SELECT N'USER_CREATE',    N'Create Users',    N'Users'
    UNION ALL SELECT N'USER_EDIT',      N'Edit Users',      N'Users'
    UNION ALL SELECT N'USER_DELETE',    N'Delete Users',    N'Users'
)
INSERT INTO dbo.tblPermission (PermissionCode, PermissionName, ModuleName, IsActive)
SELECT s.PermissionCode, s.PermissionName, s.ModuleName, 1
FROM SeedPermissions s
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.tblPermission p WHERE p.PermissionCode = s.PermissionCode
);
GO

-- Assign all permissions to Admin role
DECLARE @AdminRoleId INT = (SELECT RoleId FROM dbo.tblRole WHERE RoleName = N'Admin');
IF @AdminRoleId IS NOT NULL
BEGIN
    INSERT INTO dbo.tblRolePermission (RoleId, PermissionId)
    SELECT @AdminRoleId, p.PermissionId
    FROM dbo.tblPermission p
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.tblRolePermission rp
        WHERE rp.RoleId = @AdminRoleId AND rp.PermissionId = p.PermissionId
    );
END

-- Assign scoped permissions to Staff role
DECLARE @StaffRoleId INT = (SELECT RoleId FROM dbo.tblRole WHERE RoleName = N'Staff');
IF @StaffRoleId IS NOT NULL
BEGIN
    INSERT INTO dbo.tblRolePermission (RoleId, PermissionId)
    SELECT @StaffRoleId, p.PermissionId
    FROM dbo.tblPermission p
    WHERE p.PermissionCode IN (N'DASHBOARD_VIEW', N'PRODUCT_VIEW', N'INVENTORY_VIEW', N'ORDER_VIEW')
      AND NOT EXISTS (
          SELECT 1 FROM dbo.tblRolePermission rp
          WHERE rp.RoleId = @StaffRoleId AND rp.PermissionId = p.PermissionId
      );
END
GO

-- Stored Procedure: fetch active admin permissions dynamically from SQL Server (avoids EF LINQ joins)
CREATE OR ALTER PROCEDURE dbo.sp_GetUserPermissionsByUserId
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT DISTINCT p.PermissionCode
    FROM dbo.tblUser u
    INNER JOIN dbo.tblRole r ON r.RoleName = u.Role
    INNER JOIN dbo.tblRolePermission rp ON rp.RoleId = r.RoleId
    INNER JOIN dbo.tblPermission p ON p.PermissionId = rp.PermissionId
    WHERE u.UserId = @UserId
      AND u.IsDeleted = 0
      AND u.IsActive = 1
      AND r.IsDeleted = 0
      AND r.IsActive = 1
      AND r.IsAdminAccess = 1
      AND p.IsActive = 1
    ORDER BY p.PermissionCode;
END
GO

-- Stored Procedure: fetch admin account + role status for authentication
CREATE OR ALTER PROCEDURE dbo.sp_GetUserWithRoleForAuth
    @Identifier NVARCHAR(150)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1)
        u.UserId,
        u.FullName,
        u.Username,
        u.Email,
        u.PasswordHash,
        u.Phone,
        u.Role,
        u.IsActive,
        u.IsDeleted,
        r.RoleId,
        r.IsAdminAccess,
        r.IsActive AS RoleIsActive,
        r.IsDeleted AS RoleIsDeleted
    FROM dbo.tblUser u
    INNER JOIN dbo.tblRole r ON r.RoleName = u.Role
    WHERE u.IsDeleted = 0
      AND (u.Username = @Identifier OR u.Email = @Identifier);
END
GO
