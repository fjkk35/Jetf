using Microsoft.EntityFrameworkCore;
using Service.Data;
using Service.EnumTax;
using Service.Services.ShipmentInboundCommon;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Service.Services
{
    /// <summary>
    /// 倉庫入庫、出庫與取消出庫時，寫入要通知捷利的資料，由 JetfWeb 的排程傳送。
    /// 只加入 DbContext，由呼叫端與倉庫作業在同一個交易存檔；不是捷利的貨件會略過。
    /// 以 <see cref="JetfServiceCollectionExtensions.AddSjlWarehouseNotice{TDbContext}"/> 註冊。
    /// </summary>
    public sealed class SjlWarehouseNoticeService
    {
        /// <summary>單號欄位的長度，比捷利的上限 50 個字元長，過長的單號仍可存檔，由排程檢查後記為失敗。</summary>
        private const int TrackingNoColumnLength = 100;

        private readonly DbContext _db;

        /// <summary>
        /// 初始化捷利倉庫通知的寫入服務。
        /// </summary>
        /// <param name="db">包含 <see cref="SjlWarehouseNoticeEntity"/> 的 DbContext，須與倉庫作業使用同一個。</param>
        public SjlWarehouseNoticeService(DbContext db)
        {
            _db = db;
        }

        /// <summary>
        /// 加入入庫通知，操作時間為入庫資料的建立時間。已有出庫日期的貨件不通知。
        /// </summary>
        /// <param name="shipments">入庫的貨件，須已存檔取得主鍵。</param>
        public void AddInboundNotices(params IEnumerable<ShipmentInboundEntity> shipments) =>
            AddNotices(shipments.Where(shipment => !shipment.OutboundDate.HasValue),
                shipment => Create(shipment, SjlWarehouseNoticeType.Inbound, shipment.CreatedTime));

        /// <summary>
        /// 加入出庫通知，操作時間為出庫操作時間。沒有出庫日期的貨件不通知。
        /// </summary>
        /// <param name="shipments">已填入出庫資料的貨件。</param>
        public void AddOutboundNotices(params IEnumerable<ShipmentInboundEntity> shipments) =>
            AddNotices(shipments.Where(shipment => shipment.OutboundDate.HasValue),
                shipment => Create(shipment, SjlWarehouseNoticeType.Outbound, shipment.OutboundTime ?? shipment.OutboundDate.Value));

        /// <summary>
        /// 加入取消出庫通知，操作時間為現在，須在清除出庫資料之前呼叫。出庫時沒有通知過捷利的貨件不通知。
        /// </summary>
        /// <param name="shipments">要取消出庫、仍保留出庫資料的貨件。</param>
        public void AddCancelOutboundNotices(params IEnumerable<ShipmentInboundEntity> shipments) =>
            AddNotices(shipments.Where(IsOutboundNotified),
                shipment => Create(shipment, SjlWarehouseNoticeType.CancelOutbound, DateTime.Now));

        /// <summary>
        /// 篩選捷利的貨件，建立通知後加入 DbContext。
        /// </summary>
        /// <param name="shipments">倉庫作業的貨件，可包含其他客戶。</param>
        /// <param name="create">建立通知的方法。</param>
        private void AddNotices(IEnumerable<ShipmentInboundEntity> shipments, Func<ShipmentInboundEntity, SjlWarehouseNoticeEntity> create)
        {
            _db.Set<SjlWarehouseNoticeEntity>().AddRange(shipments
                .Where(shipment => SjlCustomerPolicy.IsSjlCustomer(shipment.DataType, shipment.CustCode))
                .Select(create));
        }

        /// <summary>
        /// 判斷出庫時是否通知過捷利：已銷毀，或已出庫且有重出單號。自提與退運沒有通知過。
        /// </summary>
        /// <param name="shipment">仍保留出庫資料的貨件。</param>
        /// <returns>通知過時為 true。</returns>
        private static bool IsOutboundNotified(ShipmentInboundEntity shipment) =>
            shipment.OutboundDate.HasValue
            && (shipment.WarehouseProcessType == (byte)WarehouseProcessType.Disposed
                || (shipment.WarehouseProcessType == (byte)WarehouseProcessType.OutBound && !string.IsNullOrWhiteSpace(shipment.OutboundTrackingNo)));

        /// <summary>
        /// 複製貨件目前的資料，建立待傳送的通知。各 API 要送哪些欄位與資料是否符合捷利的規定，由排程在傳送時處理。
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
                TrackingNo = NormalizeTrackingNo(shipment.TrackingNo),
                ReturnTrackingNo = NormalizeTrackingNo(shipment.ReturnTrackingNo),
                Size = shipment.Size,
                OutboundTrackingNo = NormalizeTrackingNo(shipment.OutboundTrackingNo),
                OutboundDate = shipment.OutboundDate?.Date,
                WarehouseProcessType = shipment.WarehouseProcessType,
                OperatedAt = operatedAt.AddTicks(-(operatedAt.Ticks % TimeSpan.TicksPerSecond)),
                CreatedTime = DateTime.Now
            };

        /// <summary>
        /// 去除單號前後空白，超過欄位長度的部分不存，空白文字視為沒有值。
        /// </summary>
        /// <param name="trackingNo">原始單號。</param>
        /// <returns>整理後的單號；沒有內容時為 null。</returns>
        private static string NormalizeTrackingNo(string trackingNo)
        {
            if (string.IsNullOrWhiteSpace(trackingNo))
            {
                return null;
            }

            trackingNo = trackingNo.Trim();
            return trackingNo.Length <= TrackingNoColumnLength ? trackingNo : trackingNo.Substring(0, TrackingNoColumnLength);
        }
    }
}
