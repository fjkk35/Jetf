-- 在 jetf 資料庫執行。用原檔版本檢查查詢後或傳送中是否有其他異動。
IF COL_LENGTH(N'dbo.SeaShenzhenOriginal', N'RowVersion') IS NULL
    ALTER TABLE dbo.SeaShenzhenOriginal ADD RowVersion ROWVERSION NOT NULL;

-- 每次人工調整各留一筆。API 請求與回應仍由原有的傳送紀錄保存。
IF OBJECT_ID(N'dbo.SeaShenzhenCodAdjustmentLog', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SeaShenzhenCodAdjustmentLog
    (
        Id BIGINT IDENTITY(1, 1) NOT NULL
            CONSTRAINT PK_SeaShenzhenCodAdjustmentLog PRIMARY KEY,
        JetfSerial NVARCHAR(50) NOT NULL,
        AdjustmentUser NVARCHAR(50) NOT NULL,
        CreatedTime DATETIME NOT NULL,
        OriginalCc FLOAT NULL,
        RequestedCc INT NOT NULL,
        AppliedTime DATETIME NULL,
        RejectionReason NVARCHAR(200) NULL,
        SeaShenzhenHctSendLogId BIGINT NULL
            CONSTRAINT FK_SeaShenzhenCodAdjustmentLog_SeaShenzhenHctSendLog
            REFERENCES dbo.SeaShenzhenHctSendLog (Id)
    );
END;

IF NOT EXISTS (SELECT 1 FROM dbo.Authority WHERE Id = N'SeaShenzhenCodAdjustment')
    INSERT INTO dbo.Authority (Id, [Text], PartnerId, Sort)
    VALUES (N'SeaShenzhenCodAdjustment', N'新遞代收金額調整', N'SeaShenzhen', 1509);
