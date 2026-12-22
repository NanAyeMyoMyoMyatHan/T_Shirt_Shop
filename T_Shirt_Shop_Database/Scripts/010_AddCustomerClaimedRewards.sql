USE [TShirtShopDB];
GO
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

IF OBJECT_ID(N'dbo.tblCustomerClaimedReward', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.tblCustomerClaimedReward
    (
        CustomerClaimedRewardId INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        UserId INT NOT NULL,
        RewardId NVARCHAR(100) NOT NULL,
        RewardName NVARCHAR(150) NOT NULL,
        RewardDescription NVARCHAR(300) NULL,
        PointCost DECIMAL(18,2) NOT NULL CONSTRAINT DF_tblCustomerClaimedReward_PointCost DEFAULT (0),
        RewardType NVARCHAR(50) NOT NULL CONSTRAINT DF_tblCustomerClaimedReward_RewardType DEFAULT (N'General'),
        DiscountPercent DECIMAL(5,2) NULL,
        DiscountAmount DECIMAL(18,2) NULL,
        ReferenceId NVARCHAR(100) NOT NULL,
        IsUsed BIT NOT NULL CONSTRAINT DF_tblCustomerClaimedReward_IsUsed DEFAULT (0),
        UsedOrderId INT NULL,
        ClaimedAt DATETIME2 NOT NULL CONSTRAINT DF_tblCustomerClaimedReward_ClaimedAt DEFAULT (SYSUTCDATETIME()),
        UsedAt DATETIME2 NULL,
        CONSTRAINT FK_tblCustomerClaimedReward_User FOREIGN KEY (UserId) REFERENCES dbo.tblUser (UserId),
        CONSTRAINT FK_tblCustomerClaimedReward_Order FOREIGN KEY (UsedOrderId) REFERENCES dbo.tblOrder (OrderId)
    );

    CREATE INDEX IX_tblCustomerClaimedReward_UserId_IsUsed
        ON dbo.tblCustomerClaimedReward (UserId, IsUsed);
END
GO
