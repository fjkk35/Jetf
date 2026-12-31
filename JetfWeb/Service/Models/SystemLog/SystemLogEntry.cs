using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Service.Models.SystemLog
{
    /// <summary>系統紀錄（JSON LOG）的一筆資料，每筆一行；沒有值的欄位不寫入。</summary>
    public sealed class SystemLogEntry
    {
        /// <summary>時間，格式 yyyy-MM-dd HH:mm:ss.fff。</summary>
        [JsonPropertyName("time")]
        public string Time { get; set; }

        /// <summary>等級：Info、Warn、Error、Fatal。</summary>
        [JsonPropertyName("level")]
        public string Level { get; set; }

        /// <summary>種類，見 <see cref="SystemLogTypes"/>。</summary>
        [JsonPropertyName("type")]
        public string Type { get; set; }

        /// <summary>同一次操作或排程的編號，用來把操作和錯誤對在一起。</summary>
        [JsonPropertyName("requestId")]
        public string RequestId { get; set; }

        /// <summary>登入帳號。</summary>
        [JsonPropertyName("user")]
        public string User { get; set; }

        /// <summary>HTTP 方法；登入紀錄為登入方式。</summary>
        [JsonPropertyName("method")]
        public string Method { get; set; }

        /// <summary>網址路徑，不含網址參數。</summary>
        [JsonPropertyName("path")]
        public string Path { get; set; }

        /// <summary>排程名稱。</summary>
        [JsonPropertyName("job")]
        public string Job { get; set; }

        /// <summary>耗時（毫秒）。</summary>
        [JsonPropertyName("costMs")]
        public long? CostMs { get; set; }

        /// <summary>HTTP 狀態碼。</summary>
        [JsonPropertyName("status")]
        public int? Status { get; set; }

        /// <summary>結果，見 <see cref="SystemLogResults"/>。</summary>
        [JsonPropertyName("result")]
        public string Result { get; set; }

        /// <summary>來源 IP。</summary>
        [JsonPropertyName("ip")]
        public string Ip { get; set; }

        /// <summary>寫入紀錄的類別。</summary>
        [JsonPropertyName("source")]
        public string Source { get; set; }

        /// <summary>說明；操作失敗時為畫面顯示的訊息，登入失敗時為原因。</summary>
        [JsonPropertyName("message")]
        public string Message { get; set; }

        /// <summary>逐筆處理時發生錯誤的對象，例如單號或檔名。</summary>
        [JsonPropertyName("target")]
        public string Target { get; set; }

        /// <summary>例外類型。</summary>
        [JsonPropertyName("errorType")]
        public string ErrorType { get; set; }

        /// <summary>例外訊息。</summary>
        [JsonPropertyName("error")]
        public string Error { get; set; }

        /// <summary>補充說明，例如 JSON 轉換失敗的欄位位置、SQL 錯誤代碼與預存程序；沒有補充時為 null。</summary>
        [JsonPropertyName("errorDetail")]
        public string ErrorDetail { get; set; }

        /// <summary>例外發生在哪個類別與方法。</summary>
        [JsonPropertyName("at")]
        public string At { get; set; }

        /// <summary>例外發生的行號；網站沒有部署 pdb 時為 null。</summary>
        [JsonPropertyName("line")]
        public int? Line { get; set; }

        /// <summary>畫面送出的參數，可能含個資；密碼與金鑰已遮蔽。提供給 AI 前要經過 SystemLogParameters.DescribeForAi。</summary>
        [JsonPropertyName("params")]
        public JsonObject Parameters { get; set; }
    }
}
