-- 在 jetf 資料庫執行。部署 JetfWeb 與 TaxPortalApi 新版本前必須先執行，否則貨件回倉相關功能與捷利 API 會失敗。
-- 倉租費，儲存處理方式時計算到當天，預設 0。執行前已處理的貨件為 0，下次儲存處理方式時才會計算。
IF COL_LENGTH(N'dbo.ShipmentInbound', N'StorageFee') IS NULL
BEGIN
    ALTER TABLE dbo.ShipmentInbound
        ADD StorageFee INT NOT NULL CONSTRAINT DF_ShipmentInbound_StorageFee DEFAULT (0);
END
ELSE IF COLUMNPROPERTY(OBJECT_ID(N'dbo.ShipmentInbound'), N'StorageFee', 'AllowsNull') = 1
BEGIN
    -- 已執行過允許 NULL 的舊版腳本時，改成預設 0。
    EXEC (N'UPDATE dbo.ShipmentInbound SET StorageFee = 0 WHERE StorageFee IS NULL;');
    EXEC (N'ALTER TABLE dbo.ShipmentInbound ALTER COLUMN StorageFee INT NOT NULL;');
    EXEC (N'ALTER TABLE dbo.ShipmentInbound ADD CONSTRAINT DF_ShipmentInbound_StorageFee DEFAULT (0) FOR StorageFee;');
END;
