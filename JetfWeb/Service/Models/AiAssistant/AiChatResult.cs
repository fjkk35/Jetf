using System.Collections.Generic;

namespace Service.Models.AiAssistant
{
    /// <summary>
    /// AI 助手回答一次提問的結果。
    /// </summary>
    public sealed class AiChatResult
    {
        /// <summary>
        /// 是否成功取得回答。
        /// </summary>
        public bool IsSuccess { get; set; }

        /// <summary>
        /// 回答內容，格式為 Markdown。
        /// </summary>
        public string Answer { get; set; }

        /// <summary>
        /// 失敗時顯示給使用者的訊息。
        /// </summary>
        public string ErrorMessage { get; set; }

        /// <summary>
        /// 回答過程中呼叫過的工具。
        /// </summary>
        public List<AiToolCallRecord> ToolCalls { get; set; } = new List<AiToolCallRecord>();

        /// <summary>
        /// 含個資的查詢結果，直接顯示給使用者，未提供給 AI。
        /// </summary>
        public List<AiResultTable> Tables { get; set; } = new List<AiResultTable>();
    }
}
