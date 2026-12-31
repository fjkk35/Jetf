using Microsoft.EntityFrameworkCore;
using Service.EnumTax;
using Service.Services.ShipmentInboundCommon;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Service.Data
{
    /// <summary>
    /// 倉庫入庫、出庫與取消出庫時，寫入要通知捷利的資料，由 JetfWeb 的排程傳送。
    /// 只加入 DbContext，由呼叫端與倉庫作業在同一個交易存檔；不是捷利的貨件會略過。
    /// </summary>
    public static class SjlWarehouseNoticeExtensions
    {
        /// <summary>捷利的出庫狀態：重出給收件人。</summary>
        private const string ShippedStatus = "出貨";

        /// <summary>捷利的出庫狀態：銷毀。</summary>
        private const string DestroyedStatus = "銷毀";

        /// <summary>捷利的貨號長度上限。</summary>
        private const int TrackingNoMaxLength = 50;

        /// <summary>捷利接受的尺寸。</summary>
        private static readonly string[] PackageSizes = { "大", "中", "小" };

        /// <summary>傳送的操作時間要帶台灣時區。</summary>
        private static readonly TimeSpan TaiwanOffset = TimeSpan.FromHours(8);

        /// <summary>沒有值的欄位不送出，中文直接寫入，方便在資料表中查看。</summary>
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        /// <summary>
        /// 加入入庫通知。已有出庫日期的貨件不通知。
        /// </summary>
        /// <param name="db">包含 <see cref="SjlWarehouseNoticeEntity"/> 的 DbContext。</param>
        /// <param name="shipments">入庫的貨件，須已存檔取得主鍵。</param>
        public static void AddSjlInboundNotices(this DbContext db, params IEnumerable<ShipmentInboundEntity> shipments) =>
            AddNotices(db, shipments.Where(shipment => !shipment.OutboundDate.HasValue), CreateInbound);

        /// <summary>
        /// 加入出庫通知。
        /// </summary>
        /// <param name="db">包含 <see cref="SjlWarehouseNoticeEntity"/> 的 DbContext。</param>
        /// <param name="shipments">已填入出庫資料的貨件。</param>
        public static void AddSjlOutboundNotices(this DbContext db, params IEnumerable<ShipmentInboundEntity> shipments) =>
            AddNotices(db, shipments, CreateOutbound);

        /// <summary>
        /// 加入取消出庫通知，須在清除出庫資料之前呼叫。
        /// </summary>
        /// <param name="db">包含 <see cref="SjlWarehouseNoticeEntity"/> 的 DbContext。</param>
        /// <param name="shipments">要取消出庫、仍保留出庫資料的貨件。</param>
        public static void AddSjlCancelOutboundNotices(this DbContext db, params IEnumerable<ShipmentInboundEntity> shipments) =>
            AddNotices(db, shipments, CreateCancelOutbound);

        /// <summary>
        /// 篩選捷利的貨件，建立通知後加入 DbContext。
        /// </summary>
        /// <param name="db">包含 <see cref="SjlWarehouseNoticeEntity"/> 的 DbContext。</param>
        /// <param name="shipments">倉庫作業的貨件，可包含其他客戶。</param>
        /// <param name="create">建立通知的方法，不需要通知時回傳 null。</param>
        private static void AddNotices(DbContext db, IEnumerable<ShipmentInboundEntity> shipments, Func<ShipmentInboundEntity, SjlWarehouseNoticeEntity> create)
        {
            db.Set<SjlWarehouseNoticeEntity>().AddRange(shipments
                .Where(shipment => SjlCustomerPolicy.IsSjlCustomer(shipment.DataType, shipment.CustCode))
                .Select(create)
                .Where(notice => notice != null));
        }

        /// <summary>
        /// 建立入庫通知，操作時間為入庫資料的建立時間。
        /// </summary>
        /// <param name="shipment">貨件入庫資料。</param>
        /// <returns>入庫通知。</returns>
        private static SjlWarehouseNoticeEntity CreateInbound(ShipmentInboundEntity shipment)
        {
            var size = Normalize(shipment.Size);
            var error = PackageSizes.Contains(size) ? null : "尺寸不是大、中、小";
            return Create(shipment, SjlWarehouseNoticeType.Inbound, shipment.CreatedTime, error, operatedAt => new
            {
                inboundDate = FormatDate(shipment.InboundDate),
                originalTrackingNo = Normalize(shipment.TrackingNo),
                returnTrackingNo = Normalize(shipment.ReturnTrackingNo),
                packageSize = size,
                operatedAt
            });
        }

        /// <summary>
        /// 建立出庫通知。倉庫狀態「已出庫」通知為出貨、「已銷毀」通知為銷毀，其他狀態捷利不接受，記為失敗。
        /// </summary>
        /// <param name="shipment">已填入出庫資料的貨件。</param>
        /// <returns>出庫通知。</returns>
        private static SjlWarehouseNoticeEntity CreateOutbound(ShipmentInboundEntity shipment)
        {
            var isDestroyed = IsStatus(shipment, WarehouseProcessType.Disposed);
            var isShipped = IsStatus(shipment, WarehouseProcessType.OutBound);
            var reissueTrackingNo = isDestroyed ? null : Normalize(shipment.OutboundTrackingNo);
            var error = !isDestroyed && !isShipped ? "倉庫狀態不是已出庫或已銷毀，捷利沒有對應的出庫狀態"
                : isShipped && reissueTrackingNo == null ? "出貨沒有重出單號"
                : null;
            return Create(shipment, SjlWarehouseNoticeType.Outbound, shipment.OutboundTime ?? shipment.OutboundDate.Value, error, operatedAt => new
            {
                inboundDate = FormatDate(shipment.InboundDate),
                originalTrackingNo = Normalize(shipment.TrackingNo),
                returnTrackingNo = Normalize(shipment.ReturnTrackingNo),
                reissueTrackingNo,
                outboundDate = FormatDate(shipment.OutboundDate.Value),
                operatedAt,
                outboundStatus = isDestroyed ? DestroyedStatus : isShipped ? ShippedStatus : null
            });
        }

        /// <summary>
        /// 建立取消出庫通知，操作時間為現在。捷利不接受取消銷毀，記為失敗並註明要人工通知。
        /// </summary>
        /// <param name="shipment">仍保留出庫資料的貨件。</param>
        /// <returns>取消出庫通知；出庫時沒有通知過捷利則為 null。</returns>
        private static SjlWarehouseNoticeEntity CreateCancelOutbound(ShipmentInboundEntity shipment)
        {
            var isDestroyed = IsStatus(shipment, WarehouseProcessType.Disposed);
            var reissueTrackingNo = Normalize(shipment.OutboundTrackingNo);
            if (!isDestroyed && (reissueTrackingNo == null || !IsStatus(shipment, WarehouseProcessType.OutBound)))
            {
                // 自提、退運等出庫沒有通知過捷利，取消時也不用通知。
                return null;
            }

            var error = isDestroyed ? "捷利 API 不能取消銷毀，請人工通知捷利" : null;
            return Create(shipment, SjlWarehouseNoticeType.CancelOutbound, DateTime.Now, error, operatedAt => new
            {
                inboundDate = FormatDate(shipment.InboundDate),
                originalTrackingNo = Normalize(shipment.TrackingNo),
                returnTrackingNo = Normalize(shipment.ReturnTrackingNo),
                reissueTrackingNo,
                operatedAt
            });
        }

        /// <summary>
        /// 建立通知。資料不符合捷利的規定時狀態為失敗並記錄原因，排程不會傳送。
        /// </summary>
        /// <param name="shipment">貨件入庫資料。</param>
        /// <param name="noticeType">通知種類。</param>
        /// <param name="operatedAt">倉庫實際操作時間。</param>
        /// <param name="error">這種通知無法傳送的原因；可以傳送時為 null。</param>
        /// <param name="createContent">以操作時間產生傳送內容，欄位名稱與順序依捷利文件。</param>
        /// <returns>待傳送或失敗的通知。</returns>
        private static SjlWarehouseNoticeEntity Create(ShipmentInboundEntity shipment, SjlWarehouseNoticeType noticeType,
            DateTime operatedAt, string error, Func<string, object> createContent)
        {
            error = ValidateTrackingNos(shipment) ?? error;

            // 傳送內容只到秒，資料庫存相同的時間。
            operatedAt = operatedAt.AddTicks(-(operatedAt.Ticks % TimeSpan.TicksPerSecond));
            var operatedAtText = new DateTimeOffset(DateTime.SpecifyKind(operatedAt, DateTimeKind.Unspecified), TaiwanOffset)
                .ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture);
            return new SjlWarehouseNoticeEntity
            {
                ShipmentInboundId = shipment.Id,
                NoticeType = noticeType,
                Status = error == null ? SjlWarehouseNoticeStatus.Pending : SjlWarehouseNoticeStatus.Failed,
                OperatedAt = operatedAt,
                RequestJson = JsonSerializer.Serialize(createContent(operatedAtText), JsonOptions),
                ResultMessage = error,
                CreatedTime = DateTime.Now
            };
        }

        /// <summary>
        /// 檢查三種通知共同的貨號欄位。
        /// </summary>
        /// <param name="shipment">貨件入庫資料。</param>
        /// <returns>無法傳送的原因；符合規定時為 null。</returns>
        private static string ValidateTrackingNos(ShipmentInboundEntity shipment)
        {
            var trackingNos = new[] { shipment.TrackingNo, shipment.ReturnTrackingNo, shipment.OutboundTrackingNo };
            return Normalize(shipment.TrackingNo) == null ? "沒有原物流貨號"
                : Normalize(shipment.ReturnTrackingNo) == null ? "沒有退貨單號"
                : trackingNos.Any(trackingNo => Normalize(trackingNo)?.Length > TrackingNoMaxLength) ? $"貨號超過 {TrackingNoMaxLength} 個字元"
                : null;
        }

        /// <summary>
        /// 判斷貨件的倉庫處理狀態。
        /// </summary>
        /// <param name="shipment">貨件入庫資料。</param>
        /// <param name="status">要比對的狀態。</param>
        /// <returns>狀態相同時為 true；沒有狀態時為 false。</returns>
        private static bool IsStatus(ShipmentInboundEntity shipment, WarehouseProcessType status) =>
            shipment.WarehouseProcessType == (byte)status;

        /// <summary>
        /// 去除前後空白，空白文字視為沒有值。
        /// </summary>
        /// <param name="value">原始文字。</param>
        /// <returns>整理後的文字；沒有內容時為 null。</returns>
        private static string Normalize(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        /// <summary>
        /// 轉成捷利的日期格式 yyyy-MM-dd。
        /// </summary>
        /// <param name="value">日期。</param>
        /// <returns>日期文字。</returns>
        private static string FormatDate(DateTime value) => value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}
