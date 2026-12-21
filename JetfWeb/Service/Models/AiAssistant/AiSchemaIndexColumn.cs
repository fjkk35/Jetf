namespace Service.Models.AiAssistant
{
    /// <summary>
    /// 索引中的一個鍵值欄位。
    /// </summary>
    public sealed class AiSchemaIndexColumn
    {
        /// <summary>
        /// 索引名稱。
        /// </summary>
        public string IndexName { get; set; }

        /// <summary>
        /// 索引類型，例如 CLUSTERED、NONCLUSTERED。
        /// </summary>
        public string IndexType { get; set; }

        /// <summary>
        /// 是否為主鍵。
        /// </summary>
        public bool IsPrimaryKey { get; set; }

        /// <summary>
        /// 是否為唯一索引。
        /// </summary>
        public bool IsUnique { get; set; }

        /// <summary>
        /// 欄位名稱。
        /// </summary>
        public string ColumnName { get; set; }

        /// <summary>
        /// 欄位在索引中的順序。
        /// </summary>
        public byte KeyOrdinal { get; set; }

        /// <summary>
        /// 是否為 INCLUDE 欄位。
        /// </summary>
        public bool IsIncluded { get; set; }
    }
}
