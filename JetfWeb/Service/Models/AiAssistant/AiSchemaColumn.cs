namespace Service.Models.AiAssistant
{
    /// <summary>
    /// 資料表的一個欄位定義。
    /// </summary>
    public sealed class AiSchemaColumn
    {
        /// <summary>
        /// 欄位名稱。
        /// </summary>
        public string ColumnName { get; set; }

        /// <summary>
        /// 資料型別，例如 nvarchar、int。
        /// </summary>
        public string DataType { get; set; }

        /// <summary>
        /// 長度，以位元組計；-1 表示 max。
        /// </summary>
        public short MaxLength { get; set; }

        /// <summary>
        /// 數值精確度。
        /// </summary>
        public byte Precision { get; set; }

        /// <summary>
        /// 小數位數。
        /// </summary>
        public byte Scale { get; set; }

        /// <summary>
        /// 是否允許 NULL。
        /// </summary>
        public bool IsNullable { get; set; }

        /// <summary>
        /// 是否為自動編號欄位。
        /// </summary>
        public bool IsIdentity { get; set; }

        /// <summary>
        /// 是否為主鍵欄位。
        /// </summary>
        public bool IsPrimaryKey { get; set; }

        /// <summary>
        /// 資料庫中記錄的欄位說明（MS_Description）。
        /// </summary>
        public string Description { get; set; }
    }
}
