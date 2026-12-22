USE [TShirtShopDB];
GO
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

IF OBJECT_ID(N'dbo.tblContactFeedback', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.tblContactFeedback
    (
        FeedbackId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_tblContactFeedback PRIMARY KEY,
        UserId INT NULL,
        FullName NVARCHAR(120) NOT NULL,
        Email NVARCHAR(150) NOT NULL,
        Subject NVARCHAR(200) NOT NULL,
        Message NVARCHAR(2000) NOT NULL,
        Status NVARCHAR(30) NOT NULL CONSTRAINT DF_tblContactFeedback_Status DEFAULT (N'New'),
        AdminNote NVARCHAR(500) NULL,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_tblContactFeedback_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt DATETIME2 NULL,
        CONSTRAINT FK_tblContactFeedback_User FOREIGN KEY (UserId) REFERENCES dbo.tblUser (UserId)
    );
END
GO
