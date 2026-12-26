-- 在 jetf 資料庫執行。部署 TaxPortalApi 新版本前必須先執行，否則捷利收退貨通知 API 會失敗。
-- 捷利通知新竹物流收退貨，由 TaxPortalApi 寫入，供貨件回倉作業使用。
IF OBJECT_ID(N'dbo.SjlReturnNotice', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SjlReturnNotice
    (
        Id INT IDENTITY(1, 1) NOT NULL
            CONSTRAINT PK_SjlReturnNotice PRIMARY KEY,
        DispatchUnit NVARCHAR(50) NOT NULL,          -- 派遣單位
        OriginalTrackingNo NVARCHAR(50) NOT NULL,    -- 原物流貨號
        ReturnerName NVARCHAR(100) NOT NULL,         -- 退貨人名稱
        ReturnerPhone NVARCHAR(50) NOT NULL,         -- 退貨人電話
        ReturnerAddr NVARCHAR(300) NOT NULL,         -- 退貨人地址
        ReceiverName NVARCHAR(100) NOT NULL,         -- 收件人名稱
        ReceiverPhone NVARCHAR(50) NOT NULL,         -- 收件人電話
        ReceiverAddr NVARCHAR(300) NOT NULL,         -- 收件人地址
        BillingCustCode NVARCHAR(50) NOT NULL,       -- 請款客代
        BillingStation NVARCHAR(50) NOT NULL,        -- 客代站所
        ReturnerStationNo NVARCHAR(50) NOT NULL,     -- 退貨人到站號碼
        ReturnTrackingNo NVARCHAR(50) NOT NULL       -- 退貨物流貨號
            CONSTRAINT UQ_SjlReturnNotice_ReturnTrackingNo UNIQUE,
        PickupDate DATE NULL,                        -- 指定取貨日
        Pieces INT NOT NULL,                         -- 件數
        CreatedTime DATETIME NOT NULL                -- 收到通知的時間
    );

    CREATE INDEX IX_SjlReturnNotice_OriginalTrackingNo
        ON dbo.SjlReturnNotice (OriginalTrackingNo);
END;
