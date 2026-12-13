using Newtonsoft.Json;

namespace Service.Services.SeaShenzhenOriginal.Domain
{
    /// <summary>
    /// 新竹物流 TransData_Json 的單筆回應。
    /// </summary>
    internal sealed class SeaShenzhenHctResponseItem
    {
        /// <summary>傳送結果代碼。</summary>
        [JsonProperty("success")]
        public string Success { get; set; }

        /// <summary>新竹物流回覆的錯誤說明。</summary>
        [JsonProperty("ErrMsg")]
        public string ErrMsg { get; set; }
    }
}
