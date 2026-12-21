namespace Service.Models.AiAssistant
{
    /// <summary>
    /// 依關鍵字搜尋資料表與欄位時的一筆結果。
    /// </summary>
    public sealed class AiSchemaTableMatch
    {
        /// <summary>
        /// 資料庫名稱。
        /// </summary>
        public string DatabaseName { get; set; }

        /// <summary>
        /// 物件類型，TABLE 或 VIEW。
        /// </summary>
        public string ObjectType { get; set; }

        /// <summary>
        /// 資料表或檢視名稱。
        /// </summary>
        public string TableName { get; set; }

        /// <summary>
        /// 符合關鍵字的欄位名稱；只有資料表名稱符合時為空白。
        /// </summary>
        public string ColumnName { get; set; }

        /// <summary>
        /// 資料表或欄位的說明。
        /// </summary>
        public string Description { get; set; }
    }
}
