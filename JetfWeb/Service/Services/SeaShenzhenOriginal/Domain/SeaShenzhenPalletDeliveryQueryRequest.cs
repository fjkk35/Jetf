namespace Service.Services.SeaShenzhenOriginal.Domain
{
    /// <summary>
    /// 轉棧板配送輸入紀錄查詢條件。
    /// </summary>
    public class SeaShenzhenPalletDeliveryQueryRequest
    {
        /// <summary>
        /// 輸入日期起。
        /// </summary>
        public string CreatedDateStart { get; set; }

        /// <summary>
        /// 輸入日期迄。
        /// </summary>
        public string CreatedDateEnd { get; set; }

        /// <summary>
        /// 派送單號查詢字串，可輸入部分單號。
        /// </summary>
        public string JetfSerial { get; set; }

        /// <summary>
        /// 頁碼。
        /// </summary>
        public int PageIndex { get; set; }

        /// <summary>
        /// 每頁筆數。
        /// </summary>
        public int PageSize { get; set; }
    }
}
