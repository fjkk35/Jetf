namespace Service.Models.AiAssistant
{
    /// <summary>
    /// 一份 AI 助手可讀取的知識文件。
    /// </summary>
    public sealed class AiKnowledgeDocument
    {
        /// <summary>
        /// 文件名稱，即不含副檔名的檔名，作為讀取文件時的識別碼。
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// 文件摘要，取自文件中「功能概要」的第一個項目或第一段文字。
        /// </summary>
        public string Summary { get; set; }
    }
}
