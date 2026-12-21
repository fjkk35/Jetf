namespace Service.Models.AiAssistant
{
    /// <summary>
    /// AI 助手的執行設定，由網站主機在啟動時建立。
    /// </summary>
    public sealed class AiAssistantOptions
    {
        /// <summary>
        /// 使用的 Claude 模型代碼。
        /// </summary>
        public string Model { get; set; }

        /// <summary>
        /// 思考強度：low、medium、high、xhigh 或 max。空白或無法辨識時使用 high。
        /// </summary>
        public string Effort { get; set; }

        /// <summary>
        /// 知識文件所在的實體目錄，內含 Markdown 檔。
        /// </summary>
        public string KnowledgeDirectory { get; set; }

        /// <summary>
        /// AI 助手執行 SELECT 查詢時使用的連線字串，建議使用只有讀取權限的帳號。
        /// </summary>
        public string QueryConnectionString { get; set; }
    }
}
