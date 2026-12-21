using System.Collections.Generic;

namespace Service.Models.AiAssistant
{
    /// <summary>
    /// 一張資料表或檢視的完整結構。
    /// </summary>
    public sealed class AiTableSchema
    {
        /// <summary>
        /// 資料庫名稱。
        /// </summary>
        public string DatabaseName { get; set; }

        /// <summary>
        /// 資料表或檢視名稱。
        /// </summary>
        public string TableName { get; set; }

        /// <summary>
        /// 物件類型，TABLE 或 VIEW。
        /// </summary>
        public string ObjectType { get; set; }

        /// <summary>
        /// 資料表說明，來自資料庫或程式中的實體類別註解。
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// 約略筆數，取自系統統計資料；檢視表為 null。
        /// </summary>
        public long? ApproximateRowCount { get; set; }

        /// <summary>
        /// 欄位清單，依欄位順序排列。
        /// </summary>
        public List<AiSchemaColumn> Columns { get; set; } = new List<AiSchemaColumn>();

        /// <summary>
        /// 索引鍵值欄位清單，依索引與欄位順序排列。
        /// </summary>
        public List<AiSchemaIndexColumn> Indexes { get; set; } = new List<AiSchemaIndexColumn>();
    }
}
