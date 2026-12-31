-- 在 jetf 資料庫執行。JetfWeb 與 PdtPortalApi 新版本都部署完成後執行一次，為還沒出庫的捷利貨件補寫入庫通知。
-- 請在沒有倉庫作業的時段部署並執行。可重複執行，已有入庫通知的貨件會略過。
-- 客戶代號與 Lib/JetfCommon/Rules/SjlCustomerPolicy.cs 相同，傳送內容與 Lib/JetfData.EFCore/SjlWarehouseNoticeExtensions.cs 相同。
INSERT INTO dbo.SjlWarehouseNotice
    (ShipmentInboundId, NoticeType, Status, OperatedAt, RequestJson, SendCount, ResultMessage, CreatedTime)
SELECT shipment.Id, 1, CASE WHEN checked.ErrorMessage IS NULL THEN 0 ELSE 2 END, CONVERT(DATETIME, content.OperatedAt, 126),
    CONCAT(
        N'{"inboundDate":"', CONVERT(CHAR(10), shipment.InboundDate, 23), N'"',
        N',"originalTrackingNo":"' + REPLACE(REPLACE(content.TrackingNo, N'\', N'\\'), N'"', N'\"') + N'"',
        N',"returnTrackingNo":"' + REPLACE(REPLACE(content.ReturnTrackingNo, N'\', N'\\'), N'"', N'\"') + N'"',
        N',"packageSize":"' + REPLACE(REPLACE(content.Size, N'\', N'\\'), N'"', N'\"') + N'"',
        N',"operatedAt":"', content.OperatedAt, N'+08:00"}'),
    0, checked.ErrorMessage, GETDATE()
FROM dbo.ShipmentInbound shipment
CROSS APPLY (
    SELECT NULLIF(LTRIM(RTRIM(shipment.TrackingNo)), N'') AS TrackingNo,
        NULLIF(LTRIM(RTRIM(shipment.ReturnTrackingNo)), N'') AS ReturnTrackingNo,
        NULLIF(LTRIM(RTRIM(shipment.Size)), N'') AS Size,
        CONVERT(VARCHAR(19), shipment.CreatedTime, 126) AS OperatedAt
) content
CROSS APPLY (
    SELECT CASE
        WHEN content.TrackingNo IS NULL THEN N'沒有原物流貨號'
        WHEN content.ReturnTrackingNo IS NULL THEN N'沒有退貨單號'
        WHEN LEN(content.TrackingNo) > 50 OR LEN(content.ReturnTrackingNo) > 50 THEN N'貨號超過 50 個字元'
        WHEN content.Size IS NULL OR content.Size NOT IN (N'大', N'中', N'小') THEN N'尺寸不是大、中、小'
    END AS ErrorMessage
) checked
WHERE shipment.OutboundDate IS NULL
    AND ((shipment.DataType = N'空運' AND shipment.CustCode IN ('00002', '00019', '00064', '00017'))
        OR (shipment.DataType = N'海運' AND shipment.CustCode IN ('CN00027', 'CN00032', 'CN00060', 'CN00063')))
    AND NOT EXISTS (
        SELECT 1
        FROM dbo.SjlWarehouseNotice notice
        WHERE notice.ShipmentInboundId = shipment.Id AND notice.NoticeType = 1)
ORDER BY shipment.Id;
