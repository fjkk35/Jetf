-- 在 jetf 資料庫執行。部署 JetfWeb 與 PdtPortalApi（手機 API）新版本前必須先執行，否則捷利貨件無法入庫與出庫。
-- 要通知捷利的入庫、出庫、取消出庫，作業當下寫入一筆，由 JetfWeb 排程「捷利倉庫通知傳送」傳送。
IF OBJECT_ID(N'dbo.SjlWarehouseNotice', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SjlWarehouseNotice
    (
        Id INT IDENTITY(1, 1) NOT NULL
            CONSTRAINT PK_SjlWarehouseNotice PRIMARY KEY,
        ShipmentInboundId INT NOT NULL,      -- 貨件入庫資料主鍵 ShipmentInbound.Id
        NoticeType TINYINT NOT NULL,         -- 1 入庫、2 出庫、3 取消出庫
        Status TINYINT NOT NULL,             -- 0 待傳送、1 已接收、2 失敗（不再傳送；要重送時 Status 與 SendCount 都改為 0）
        OperatedAt DATETIME NOT NULL,        -- 倉庫實際操作時間，精確到秒
        RequestJson NVARCHAR(1000) NOT NULL, -- 傳送內容，作業當下的資料
        SendCount INT NOT NULL,              -- 已傳送次數，滿 5 次仍沒有成功時不再重送
        HttpStatus INT NULL,                 -- 最近一次回應的 HTTP 狀態碼
        ResultMessage NVARCHAR(500) NULL,    -- 最近一次的回應訊息或無法傳送的原因
        CreatedTime DATETIME NOT NULL,       -- 建立時間
        SentTime DATETIME NULL               -- 最近一次傳送時間
    );

    CREATE INDEX IX_SjlWarehouseNotice_Status
        ON dbo.SjlWarehouseNotice (Status, ShipmentInboundId);
END;
