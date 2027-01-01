using Newtonsoft.Json;

namespace Service.Services.Job.SjlWarehouseNoticeJob.Domain
{
    /// <summary>
    /// 傳給捷利倉庫通知 API 的內容，欄位名稱與順序依捷利文件；這種通知用不到的欄位為 null，不會送出。
    /// </summary>
    public sealed class SjlWarehouseNoticeRequest
    {
        /// <summary>
        /// 入庫日期，格式 yyyy-MM-dd。
        /// </summary>
        [JsonProperty("inboundDate")]
        public string InboundDate { get; set; }

        /// <summary>
        /// 原物流貨號。
        /// </summary>
        [JsonProperty("originalTrackingNo")]
        public string OriginalTrackingNo { get; set; }

        /// <summary>
        /// 退貨單號；貨件沒有退貨單號時送出空字串。
        /// </summary>
        [JsonProperty("returnTrackingNo")]
        public string ReturnTrackingNo { get; set; }

        /// <summary>
        /// 尺寸：大、中、小；只用於入庫。
        /// </summary>
        [JsonProperty("packageSize")]
        public string PackageSize { get; set; }

        /// <summary>
        /// 重出單號；用於出貨與取消出庫。
        /// </summary>
        [JsonProperty("reissueTrackingNo")]
        public string ReissueTrackingNo { get; set; }

        /// <summary>
        /// 出庫日期，格式 yyyy-MM-dd；只用於出庫。
        /// </summary>
        [JsonProperty("outboundDate")]
        public string OutboundDate { get; set; }

        /// <summary>
        /// 倉庫實際操作時間，帶台灣時區。
        /// </summary>
        [JsonProperty("operatedAt")]
        public string OperatedAt { get; set; }

        /// <summary>
        /// 出庫狀態：出貨、銷毀；只用於出庫。
        /// </summary>
        [JsonProperty("outboundStatus")]
        public string OutboundStatus { get; set; }
    }
}
