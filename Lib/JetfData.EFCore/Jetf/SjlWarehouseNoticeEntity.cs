using Service.EnumTax;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Service.Data
{
    /// <summary>
    /// 回傳給捷利的入庫、出庫與取消出庫通知，每次倉庫作業當下寫入一筆，由排程傳送。
    /// </summary>
    [Table("SjlWarehouseNotice", Schema = "dbo")]
    public sealed class SjlWarehouseNoticeEntity
    {
        /// <summary>
        /// 資料主鍵，同一貨件依此順序傳送。
        /// </summary>
        [Key]
        public int Id { get; set; }

        /// <summary>
        /// 貨件入庫資料主鍵，對應 ShipmentInbound.Id。
        /// </summary>
        public int ShipmentInboundId { get; set; }

        /// <summary>
        /// 通知種類。
        /// </summary>
        public SjlWarehouseNoticeType NoticeType { get; set; }

        /// <summary>
        /// 傳送狀態。
        /// </summary>
        public SjlWarehouseNoticeStatus Status { get; set; }

        /// <summary>
        /// 入庫日期。這個欄位到 OperatedAt 為作業當下的資料，與 ShipmentInbound 同名的欄位內容相同；傳送時以這些欄位組成內容，更正後重送會使用新的值。
        /// </summary>
        [Column(TypeName = "date")]
        public DateTime InboundDate { get; set; }

        /// <summary>
        /// 單號，捷利的原物流貨號。
        /// </summary>
        public string TrackingNo { get; set; }

        /// <summary>
        /// 退貨單號。
        /// </summary>
        public string ReturnTrackingNo { get; set; }

        /// <summary>
        /// 尺寸：大、中、小；只有入庫會傳送。
        /// </summary>
        public string Size { get; set; }

        /// <summary>
        /// 出庫單號，捷利的重出單號；出貨與取消出庫會傳送。
        /// </summary>
        public string OutboundTrackingNo { get; set; }

        /// <summary>
        /// 出庫日期，取消出庫時為被取消的出庫日期；只有出庫會傳送。
        /// </summary>
        [Column(TypeName = "date")]
        public DateTime? OutboundDate { get; set; }

        /// <summary>
        /// 倉庫處理狀態代碼，已出庫通知為出貨、已銷毀通知為銷毀，取消出庫時為被取消的狀態；只有出庫會傳送。
        /// </summary>
        public byte? WarehouseProcessType { get; set; }

        /// <summary>
        /// 倉庫實際操作時間，精確到秒：入庫為貨件的建立時間，出庫為出庫操作時間，取消出庫為取消的時間。
        /// </summary>
        public DateTime OperatedAt { get; set; }

        /// <summary>
        /// 已傳送次數，達到上限仍沒有成功時不再重送。
        /// </summary>
        public int SendCount { get; set; }

        /// <summary>
        /// 最近一次回應的 HTTP 狀態碼；尚未傳送或沒有收到回應時為空值。
        /// </summary>
        public int? HttpStatus { get; set; }

        /// <summary>
        /// 最近一次的回應訊息或無法傳送的原因。
        /// </summary>
        public string ResultMessage { get; set; }

        /// <summary>
        /// 建立時間。
        /// </summary>
        public DateTime CreatedTime { get; set; }

        /// <summary>
        /// 最近一次傳送時間。
        /// </summary>
        public DateTime? SentTime { get; set; }
    }
}
