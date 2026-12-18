USE [TShirtShopDB];
GO
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

IF COL_LENGTH(N'dbo.tblUser', N'ProfileImageUrl') IS NULL
BEGIN
    ALTER TABLE dbo.tblUser
        ADD ProfileImageUrl NVARCHAR(500) NULL;
END
GO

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
        u.ProfileImageUrl,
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
