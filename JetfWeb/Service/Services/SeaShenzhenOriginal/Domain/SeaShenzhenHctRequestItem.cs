using Newtonsoft.Json;

namespace Service.Services.SeaShenzhenOriginal.Domain
{
    /// <summary>
    /// 新竹物流 TransData_Json 的單筆託運資料。
    /// </summary>
    internal sealed class SeaShenzhenHctRequestItem
    {
        /// <summary>報關號碼。</summary>
        [JsonProperty("epino")]
        public string Epino { get; set; }

        /// <summary>收件人姓名。</summary>
        [JsonProperty("ercsig")]
        public string Ercsig { get; set; }

        /// <summary>收件人電話。</summary>
        [JsonProperty("ertel1")]
        public string Ertel1 { get; set; }

        /// <summary>收件地址。</summary>
        [JsonProperty("eraddr")]
        public string Eraddr { get; set; }

        /// <summary>件數。</summary>
        [JsonProperty("ejamt")]
        public string Ejamt { get; set; }

        /// <summary>重量。</summary>
        [JsonProperty("eqamt")]
        public string Eqamt { get; set; }

        /// <summary>客戶代號。</summary>
        [JsonProperty("escsno")]
        public string Escsno { get; set; }

        /// <summary>託運單號。</summary>
        [JsonProperty("edelno")]
        public string Edelno { get; set; }

        /// <summary>代收金額。</summary>
        [JsonProperty("eqmny")]
        public string Eqmny { get; set; }
    }
}
