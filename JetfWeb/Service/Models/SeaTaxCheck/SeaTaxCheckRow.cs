namespace Service.Models.SeaTaxCheck
{
    /// <summary>
    /// 海運稅金檢核結果。
    /// </summary>
    public sealed class SeaTaxCheckRow
    {
        /// <summary>
        /// 作業區顯示名稱。
        /// </summary>
        public string workArea { get; set; }

        /// <summary>
        /// 最近一次執行時間，格式為 yyyy-MM-dd HH:mm:ss，無時間時為空值。
        /// </summary>
        public string executedAt { get; set; }
    }
}
