using System;
using System.Collections.Generic;

namespace Service.Models.AiAssistant
{
    /// <summary>
    /// 從程式中 EF 實體類別的 XML 註解整理出的資料表與欄位說明。
    /// </summary>
    public sealed class AiEntityTableDocumentation
    {
        /// <summary>
        /// 資料庫名稱。
        /// </summary>
        public string DatabaseName { get; set; }

        /// <summary>
        /// 資料表名稱。
        /// </summary>
        public string TableName { get; set; }

        /// <summary>
        /// 資料表說明。
        /// </summary>
        public string Summary { get; set; }

        /// <summary>
        /// 欄位說明，鍵為欄位名稱，不分大小寫。
        /// </summary>
        public Dictionary<string, string> ColumnSummaries { get; set; } =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    }
}
