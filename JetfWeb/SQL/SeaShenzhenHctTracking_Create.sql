-- 在 jetf 資料庫執行。部署新版本前必須先執行，否則所有讀取新遞託運資料的功能都會因缺少欄位而失敗。
SET XACT_ABORT ON;
BEGIN TRANSACTION;

-- 新遞物流貨號的新竹物流貨況，由排程寫入，相同貨況只保留一筆。
IF OBJECT_ID(N'dbo.SeaShenzhenHctTracking', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SeaShenzhenHctTracking
    (
        Id BIGINT IDENTITY(1, 1) NOT NULL
            CONSTRAINT PK_SeaShenzhenHctTracking PRIMARY KEY,
        JetfSerial NVARCHAR(50) NOT NULL,
        TrackingTime DATETIME NOT NULL,
        Status NVARCHAR(500) NULL,
        StatusCode NVARCHAR(10) NULL,
        CreatedTime DATETIME NOT NULL
    );

    CREATE INDEX IX_SeaShenzhenHctTracking_JetfSerial_TrackingTime
        ON dbo.SeaShenzhenHctTracking (JetfSerial, TrackingTime);
END;

-- 新遞物流貨號的配送狀態，每個貨號一筆，由排程依最早與最新的貨況更新。
IF OBJECT_ID(N'dbo.SeaShenzhenHctDelivery', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SeaShenzhenHctDelivery
    (
        Id INT IDENTITY(1, 1) NOT NULL
            CONSTRAINT PK_SeaShenzhenHctDelivery PRIMARY KEY,
        JetfSerial NVARCHAR(50) NOT NULL
            CONSTRAINT UQ_SeaShenzhenHctDelivery_JetfSerial UNIQUE,
        ShipDate DATETIME NOT NULL,
        DeliveryDate DATETIME NOT NULL,
        DeliveryStatus NVARCHAR(500) NULL,
        UpdatedTime DATETIME NOT NULL
    );
END;

-- 已結案的託運資料，排程不再查詢貨況。
IF COL_LENGTH(N'dbo.SeaShenzhenOriginal', N'IsHctClosed') IS NULL
    ALTER TABLE dbo.SeaShenzhenOriginal
        ADD IsHctClosed BIT NOT NULL
            CONSTRAINT DF_SeaShenzhenOriginal_IsHctClosed DEFAULT (0);

COMMIT TRANSACTION;
