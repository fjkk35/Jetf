namespace Service.Models.AiAssistant
{
    /// <summary>
    /// 資料表或檢視的基本資訊，查詢完整結構時的第一個結果集。
    /// </summary>
    public sealed class AiSchemaTableHeader
    {
        /// <summary>
        /// 資料表或檢視名稱。
        /// </summary>
        public string TableName { get; set; }

        /// <summary>
        /// 物件類型，TABLE 或 VIEW。
        /// </summary>
        public string ObjectType { get; set; }

        /// <summary>
        /// 資料庫中記錄的資料表說明（MS_Description）。
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// 系統統計的約略筆數。
        /// </summary>
        public long? RowCount { get; set; }
    }
}
