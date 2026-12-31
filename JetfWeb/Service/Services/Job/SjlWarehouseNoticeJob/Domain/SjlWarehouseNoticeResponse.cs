using Newtonsoft.Json;

namespace Service.Services.Job.SjlWarehouseNoticeJob.Domain
{
    /// <summary>
    /// 捷利倉庫通知 API 的回應內容。
    /// </summary>
    public sealed class SjlWarehouseNoticeResponse
    {
        /// <summary>
        /// 是否接收成功。
        /// </summary>
        [JsonProperty("isSuccess")]
        public bool IsSuccess { get; set; }

        /// <summary>
        /// 結果代碼，與 HTTP 狀態碼相同。
        /// </summary>
        [JsonProperty("code")]
        public int Code { get; set; }

        /// <summary>
        /// 結果說明。
        /// </summary>
        [JsonProperty("message")]
        public string Message { get; set; }
    }
}
