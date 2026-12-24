USE [TShirtShopDB];
GO
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

IF OBJECT_ID(N'dbo.tblUserDeviceToken', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.tblUserDeviceToken
    (
        UserDeviceTokenId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_tblUserDeviceToken PRIMARY KEY,
        UserId INT NOT NULL,
        DeviceToken NVARCHAR(500) NOT NULL,
        DeviceType NVARCHAR(30) NOT NULL CONSTRAINT DF_tblUserDeviceToken_DeviceType DEFAULT (N'Web'),
        IsActive BIT NOT NULL CONSTRAINT DF_tblUserDeviceToken_IsActive DEFAULT (1),
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_tblUserDeviceToken_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt DATETIME2 NOT NULL CONSTRAINT DF_tblUserDeviceToken_UpdatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_tblUserDeviceToken_User FOREIGN KEY (UserId) REFERENCES dbo.tblUser (UserId)
    );

    CREATE UNIQUE INDEX UX_tblUserDeviceToken_DeviceToken
        ON dbo.tblUserDeviceToken (DeviceToken);

    CREATE INDEX IX_tblUserDeviceToken_UserId_IsActive
        ON dbo.tblUserDeviceToken (UserId, IsActive);
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_GetNotificationTargetCustomers
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        u.UserId,
        u.FullName,
        u.Email,
        u.Phone,
        COUNT(t.UserDeviceTokenId) AS DeviceCount,
        MAX(t.UpdatedAt) AS LastActiveAt
    FROM dbo.tblUser u
    INNER JOIN dbo.tblUserDeviceToken t
        ON t.UserId = u.UserId
       AND t.IsActive = 1
    WHERE u.IsDeleted = 0
      AND u.IsActive = 1
    GROUP BY
        u.UserId,
        u.FullName,
        u.Email,
        u.Phone
    ORDER BY
        MAX(t.UpdatedAt) DESC,
        u.FullName ASC;
END
GO
