using Service.EnumTax;

namespace Service.Services.Job.SjlWarehouseNoticeJob.Domain
{
    /// <summary>
    /// 單次傳送的結果。
    /// </summary>
    public sealed class SjlWarehouseNoticeSendResult
    {
        /// <summary>
        /// 傳送後的狀態；待傳送代表下次排程以相同內容重送。
        /// </summary>
        public SjlWarehouseNoticeStatus Status { get; set; }

        /// <summary>
        /// HTTP 狀態碼；沒有收到回應時為空值。
        /// </summary>
        public int? HttpStatus { get; set; }

        /// <summary>
        /// 捷利的回應訊息或錯誤說明。
        /// </summary>
        public string Message { get; set; }
    }
}
