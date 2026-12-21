USE [TShirtShopDB];
GO
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

IF OBJECT_ID(N'dbo.tblCategory', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.tblCategory
    (
        CategoryId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Categories PRIMARY KEY,
        CategoryName NVARCHAR(100) NOT NULL,
        Description NVARCHAR(250) NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_Categories_IsActive DEFAULT ((1)),
        IsDeleted BIT NOT NULL CONSTRAINT DF_Categories_IsDeleted DEFAULT ((0)),
        DeletedAt DATETIME2 NULL,
        DeletedBy INT NULL,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Categories_CreatedAt DEFAULT (GETUTCDATE()),
        UpdatedAt DATETIME2 NULL,
        CONSTRAINT FK_Categories_DeletedBy FOREIGN KEY (DeletedBy) REFERENCES dbo.tblUser (UserId)
    );
END
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE name = N'UX_Categories_Name_Active'
      AND object_id = OBJECT_ID(N'dbo.tblCategory')
)
BEGIN
    CREATE UNIQUE INDEX UX_Categories_Name_Active
        ON dbo.tblCategory (CategoryName)
        WHERE (IsDeleted = 0);
END
GO

IF COL_LENGTH(N'dbo.tblProduct', N'CategoryId') IS NULL
BEGIN
    ALTER TABLE dbo.tblProduct ADD CategoryId INT NULL;
END
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.foreign_keys
    WHERE name = N'FK_Products_Categories'
      AND parent_object_id = OBJECT_ID(N'dbo.tblProduct')
)
BEGIN
    ALTER TABLE dbo.tblProduct
        ADD CONSTRAINT FK_Products_Categories FOREIGN KEY (CategoryId) REFERENCES dbo.tblCategory (CategoryId);
END
GO

DECLARE @Now DATETIME2 = GETUTCDATE();

DECLARE @Categories TABLE (CategoryName NVARCHAR(100));
INSERT INTO @Categories (CategoryName)
VALUES
    (N'Basic T-shirts'),
    (N'Oversized T-shirts'),
    (N'Graphic T-shirts'),
    (N'Crop T-shirts'),
    (N'Polo T-shirts'),
    (N'Long Sleeve T-shirts'),
    (N'V-Neck T-shirts'),
    (N'Striped T-shirts');

INSERT INTO dbo.tblCategory (CategoryName, IsActive, IsDeleted, CreatedAt)
SELECT c.CategoryName, 1, 0, @Now
FROM @Categories c
WHERE NOT EXISTS (
    SELECT 1
    FROM dbo.tblCategory existing
    WHERE existing.CategoryName = c.CategoryName
      AND existing.IsDeleted = 0
);
GO

-- Assign categories to existing seeded products where CategoryId is null
UPDATE p
SET p.CategoryId = c.CategoryId
FROM dbo.tblProduct p
INNER JOIN dbo.tblCategory c ON c.IsDeleted = 0
WHERE p.CategoryId IS NULL
  AND (
      (p.ProductCode = N'TL-OVR-01' AND c.CategoryName = N'Oversized T-shirts')
      OR (p.ProductCode = N'TL-GRP-02' AND c.CategoryName = N'Graphic T-shirts')
      OR (p.ProductCode = N'TL-PRT-04' AND c.CategoryName = N'Graphic T-shirts')
      OR (p.ProductCode IN (N'EVD-TEE-01', N'TL-PKT-03', N'TL-BAS-06') AND c.CategoryName = N'Basic T-shirts')
  );
GO
