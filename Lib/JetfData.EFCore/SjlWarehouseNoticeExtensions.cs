using Microsoft.EntityFrameworkCore;
using Service.EnumTax;
using Service.Services.ShipmentInboundCommon;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Service.Data
{
    /// <summary>
    /// 倉庫入庫、出庫與取消出庫時，寫入要通知捷利的資料，由 JetfWeb 的排程傳送。
    /// 只加入 DbContext，由呼叫端與倉庫作業在同一個交易存檔；不是捷利的貨件會略過。
    /// </summary>
    public static class SjlWarehouseNoticeExtensions
    {
        /// <summary>單號欄位的長度，比捷利的上限 50 個字元長，過長的單號仍可存檔，由排程檢查後記為失敗。</summary>
        private const int TrackingNoColumnLength = 100;

        /// <summary>Size 欄位的長度。</summary>
        private const int SizeColumnLength = 20;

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
            var notice = Create(shipment, SjlWarehouseNoticeType.Inbound, shipment.CreatedTime);
            notice.Size = Normalize(shipment.Size, SizeColumnLength);
            return notice;
        }

        /// <summary>
        /// 建立出庫通知。
        /// </summary>
        /// <param name="shipment">已填入出庫資料的貨件。</param>
        /// <returns>出庫通知。</returns>
        private static SjlWarehouseNoticeEntity CreateOutbound(ShipmentInboundEntity shipment) =>
            CreateWithOutboundData(shipment, SjlWarehouseNoticeType.Outbound, shipment.OutboundTime ?? shipment.OutboundDate.Value);

        /// <summary>
        /// 建立取消出庫通知，操作時間為現在。
        /// </summary>
        /// <param name="shipment">仍保留出庫資料的貨件。</param>
        /// <returns>取消出庫通知；出庫時沒有通知過捷利則為 null，例如自提與退運。</returns>
        private static SjlWarehouseNoticeEntity CreateCancelOutbound(ShipmentInboundEntity shipment)
        {
            var notice = CreateWithOutboundData(shipment, SjlWarehouseNoticeType.CancelOutbound, DateTime.Now);
            var isNotified = notice.WarehouseProcessType == (byte)WarehouseProcessType.Disposed
                || (notice.WarehouseProcessType == (byte)WarehouseProcessType.OutBound && notice.OutboundTrackingNo != null);
            return isNotified ? notice : null;
        }

        /// <summary>
        /// 建立包含出庫資料的通知。
        /// </summary>
        /// <param name="shipment">有出庫資料的貨件。</param>
        /// <param name="noticeType">通知種類。</param>
        /// <param name="operatedAt">倉庫實際操作時間。</param>
        /// <returns>待傳送的通知。</returns>
        private static SjlWarehouseNoticeEntity CreateWithOutboundData(ShipmentInboundEntity shipment, SjlWarehouseNoticeType noticeType, DateTime operatedAt)
        {
            var notice = Create(shipment, noticeType, operatedAt);
            notice.OutboundDate = shipment.OutboundDate?.Date;
            notice.OutboundTrackingNo = Normalize(shipment.OutboundTrackingNo, TrackingNoColumnLength);
            notice.WarehouseProcessType = shipment.WarehouseProcessType;
            return notice;
        }

        /// <summary>
        /// 建立待傳送的通知，填入三種通知共同的欄位。資料是否符合捷利的規定由排程在傳送前檢查。
        /// </summary>
        /// <param name="shipment">貨件入庫資料。</param>
        /// <param name="noticeType">通知種類。</param>
        /// <param name="operatedAt">倉庫實際操作時間，只保留到秒。</param>
        /// <returns>待傳送的通知。</returns>
        private static SjlWarehouseNoticeEntity Create(ShipmentInboundEntity shipment, SjlWarehouseNoticeType noticeType, DateTime operatedAt) =>
            new SjlWarehouseNoticeEntity
            {
                ShipmentInboundId = shipment.Id,
                NoticeType = noticeType,
                Status = SjlWarehouseNoticeStatus.Pending,
                InboundDate = shipment.InboundDate.Date,
                TrackingNo = Normalize(shipment.TrackingNo, TrackingNoColumnLength),
                ReturnTrackingNo = Normalize(shipment.ReturnTrackingNo, TrackingNoColumnLength),
                OperatedAt = operatedAt.AddTicks(-(operatedAt.Ticks % TimeSpan.TicksPerSecond)),
                CreatedTime = DateTime.Now
            };

        /// <summary>
        /// 去除前後空白並限制長度，空白文字視為沒有值。
        /// </summary>
        /// <param name="value">原始文字。</param>
        /// <param name="maxLength">欄位長度，超過的部分不存。</param>
        /// <returns>整理後的文字；沒有內容時為 null。</returns>
        private static string Normalize(string value, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            value = value.Trim();
            return value.Length <= maxLength ? value : value.Substring(0, maxLength);
        }
    }
}
