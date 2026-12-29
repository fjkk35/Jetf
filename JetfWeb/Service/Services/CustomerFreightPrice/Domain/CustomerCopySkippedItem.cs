namespace Service.Services.CustomerFreightPrice.Domain
{
    /// <summary>
    /// 因日期重疊而沒有複製的一筆資料。
    /// </summary>
    public sealed class CustomerCopySkippedItem
    {
        /// <summary>
        /// 客戶代號。
        /// </summary>
        public string CustCode { get; set; }

        /// <summary>
        /// 客戶名稱。
        /// </summary>
        public string CustName { get; set; }

        /// <summary>
        /// 資料種類與內容，例如「作業服務費 3.5%」。
        /// </summary>
        public string Content { get; set; }

        /// <summary>
        /// 要複製的起迄日期。
        /// </summary>
        public string Period { get; set; }

        /// <summary>
        /// 這個客戶已設定、與它重疊的起迄日期。
        /// </summary>
        public string ExistingPeriod { get; set; }
    }
}
