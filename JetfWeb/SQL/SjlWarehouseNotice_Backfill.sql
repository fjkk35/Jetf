-- 在 jetf 資料庫執行。JetfWeb 與 PdtPortalApi 新版本都部署完成後執行一次，為還沒出庫的捷利貨件補寫入庫通知。
-- 請在沒有倉庫作業的時段部署並執行。可重複執行，已有入庫通知的貨件會略過。
-- 客戶代號與 Lib/JetfCommon/Rules/SjlCustomerPolicy.cs 相同，欄位內容與 Lib/JetfData.EFCore/SjlWarehouseNoticeExtensions.cs 相同。
-- 資料不符合捷利規定的，由排程在傳送前記為失敗並寫明原因。
INSERT INTO dbo.SjlWarehouseNotice
    (ShipmentInboundId, NoticeType, Status, InboundDate, TrackingNo, ReturnTrackingNo, Size, OperatedAt, SendCount, CreatedTime)
SELECT shipment.Id, 1, 0, shipment.InboundDate,
    NULLIF(LEFT(LTRIM(RTRIM(shipment.TrackingNo)), 100), N''),
    NULLIF(LEFT(LTRIM(RTRIM(shipment.ReturnTrackingNo)), 100), N''),
    NULLIF(LEFT(LTRIM(RTRIM(shipment.Size)), 20), N''),
    CONVERT(DATETIME, CONVERT(VARCHAR(19), shipment.CreatedTime, 126), 126),
    0, GETDATE()
FROM dbo.ShipmentInbound shipment
WHERE shipment.OutboundDate IS NULL
    AND ((shipment.DataType = N'空運' AND shipment.CustCode IN ('00002', '00019', '00064', '00017'))
        OR (shipment.DataType = N'海運' AND shipment.CustCode IN ('CN00027', 'CN00032', 'CN00060', 'CN00063')))
    AND NOT EXISTS (
        SELECT 1
        FROM dbo.SjlWarehouseNotice notice
        WHERE notice.ShipmentInboundId = shipment.Id AND notice.NoticeType = 1)
ORDER BY shipment.Id;
