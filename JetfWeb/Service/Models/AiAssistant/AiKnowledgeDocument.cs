using System.Collections.Generic;

namespace Service.Models.AiAssistant
{
    /// <summary>
    /// 一份帳號可以讀取的知識文件。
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

        /// <summary>
        /// 文件內容，已移除權限標記與帳號沒有權限的章節。
        /// </summary>
        public string Content { get; set; }

        /// <summary>
        /// 文件涵蓋、但帳號沒有權限的功能名稱。
        /// </summary>
        public IReadOnlyList<string> DeniedFunctions { get; set; }
    }
}
