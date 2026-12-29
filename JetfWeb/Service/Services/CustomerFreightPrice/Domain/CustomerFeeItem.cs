namespace Service.Services.CustomerFreightPrice.Domain
{
    /// <summary>
    /// 客戶費用視窗中一筆紀錄的共用內容。
    /// </summary>
    public abstract class CustomerFeeItem
    {
        /// <summary>
        /// 費用識別碼。
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// 運價開始日期，yyyy-MM-dd。
        /// </summary>
        public string StartDate { get; set; }

        /// <summary>
        /// 運價結束日期，yyyy-MM-dd。
        /// </summary>
        public string EndDate { get; set; }

        /// <summary>
        /// 今天是否適用。
        /// </summary>
        public bool IsCurrent { get; set; }
    }
}
