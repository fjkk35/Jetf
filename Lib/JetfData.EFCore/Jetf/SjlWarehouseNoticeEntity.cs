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
        /// 倉庫實際操作時間，精確到秒。
        /// </summary>
        public DateTime OperatedAt { get; set; }

        /// <summary>
        /// 傳送內容，為作業當下的資料，重送時使用相同內容。
        /// </summary>
        public string RequestJson { get; set; }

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
