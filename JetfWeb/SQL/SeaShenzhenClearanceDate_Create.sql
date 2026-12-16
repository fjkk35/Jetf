-- 在 jetf 資料庫執行。部署新版本前建立清關日期表及權限，歷史回填另見 SeaShenzhenClearanceDate_Backfill.sql。
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.SeaShenzhenClearanceDate', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SeaShenzhenClearanceDate
    (
        Id INT IDENTITY(1, 1) NOT NULL
            CONSTRAINT PK_SeaShenzhenClearanceDate PRIMARY KEY,
        MainNumber NVARCHAR(100) NOT NULL
            CONSTRAINT UQ_SeaShenzhenClearanceDate_MainNumber UNIQUE,
        DataDate DATE NOT NULL,
        DataType INT NOT NULL,
        ClearanceDate DATE NULL,
        CreatedUser NVARCHAR(50) NULL,
        CreatedTime DATETIME NOT NULL,
        ModifiedUser NVARCHAR(50) NULL,
        ModifiedTime DATETIME NULL,
        RowVersion ROWVERSION NOT NULL
    );
END;

IF NOT EXISTS (SELECT 1 FROM dbo.Authority WHERE Id = N'SeaShenzhenClearanceDate')
    INSERT INTO dbo.Authority (Id, [Text], PartnerId, Sort)
    VALUES (N'SeaShenzhenClearanceDate', N'新遞輸入清關日期', N'SeaShenzhen', 1510);

COMMIT TRANSACTION;
