-- 在 jetf 資料庫執行。部署 JetfWeb 與 PdtPortalApi（手機 API）新版本前必須先執行，否則捷利貨件無法入庫與出庫。
-- 要通知捷利的入庫、出庫、取消出庫，作業當下寫入一筆，由 JetfWeb 排程「捷利倉庫通知傳送」傳送。
IF OBJECT_ID(N'dbo.SjlWarehouseNotice', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SjlWarehouseNotice
    (
        Id INT IDENTITY(1, 1) NOT NULL
            CONSTRAINT PK_SjlWarehouseNotice PRIMARY KEY,
        ShipmentInboundId INT NOT NULL,        -- 貨件入庫資料主鍵 ShipmentInbound.Id
        NoticeType TINYINT NOT NULL,           -- 1 入庫、2 出庫、3 取消出庫
        Status TINYINT NOT NULL,               -- 0 待傳送、1 已接收、2 失敗（不再傳送；要重送時先更正下列內容，再把 Status 與 SendCount 都改為 0）

        -- 傳送內容，作業當下的資料，傳送時以這些欄位組成；與 ShipmentInbound 同名的欄位內容相同
        InboundDate DATE NOT NULL,             -- 入庫日期
        TrackingNo NVARCHAR(100) NULL,         -- 單號，捷利的原物流貨號，捷利上限 50 個字元
        ReturnTrackingNo NVARCHAR(100) NULL,   -- 退貨單號，捷利上限 50 個字元
        Size NVARCHAR(20) NULL,                -- 尺寸：大、中、小（入庫會傳送）
        OutboundTrackingNo NVARCHAR(100) NULL, -- 出庫單號，捷利的重出單號（出貨、取消出庫會傳送），捷利上限 50 個字元
        OutboundDate DATE NULL,                -- 出庫日期（出庫會傳送）
        WarehouseProcessType TINYINT NULL,     -- 倉庫處理狀態：1 已出庫（捷利的出貨）、4 已銷毀（捷利的銷毀）；其他狀態捷利不接受（出庫會傳送）
        OperatedAt DATETIME NOT NULL,          -- 倉庫實際操作時間，精確到秒（入庫為貨件建立時間、出庫為出庫操作時間、取消出庫為取消時間）

        -- 傳送結果
        SendCount INT NOT NULL,                -- 已傳送次數，滿 5 次仍沒有成功時不再重送
        HttpStatus INT NULL,                   -- 最近一次回應的 HTTP 狀態碼
        ResultMessage NVARCHAR(500) NULL,      -- 最近一次的回應訊息或無法傳送的原因
        CreatedTime DATETIME NOT NULL,         -- 建立時間
        SentTime DATETIME NULL                 -- 最近一次傳送時間
    );

    CREATE INDEX IX_SjlWarehouseNotice_Status
        ON dbo.SjlWarehouseNotice (Status, ShipmentInboundId);
END;
