namespace Service.Models.AiAssistant
{
    /// <summary>
    /// AI 助手回答過程中呼叫過的一次工具，供畫面顯示查詢步驟。
    /// </summary>
    public sealed class AiToolCallRecord
    {
        /// <summary>
        /// 工具名稱。
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// 呼叫內容摘要，例如查詢的資料表名稱。
        /// </summary>
        public string Summary { get; set; }

        /// <summary>
        /// 工具是否執行成功。
        /// </summary>
        public bool IsSuccess { get; set; }
    }
}
