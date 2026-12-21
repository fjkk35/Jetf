namespace Service.Models.AiAssistant
{
    /// <summary>
    /// 對話中的一則訊息，只保留文字內容。
    /// </summary>
    public sealed class AiChatMessage
    {
        /// <summary>
        /// 發言者，值為 user 或 assistant。
        /// </summary>
        public string Role { get; set; }

        /// <summary>
        /// 訊息文字。
        /// </summary>
        public string Content { get; set; }
    }
}
