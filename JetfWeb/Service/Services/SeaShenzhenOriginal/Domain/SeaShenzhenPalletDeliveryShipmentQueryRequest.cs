namespace Service.Services.SeaShenzhenOriginal.Domain
{
    /// <summary>
    /// 貨件轉棧板配送查詢條件。
    /// </summary>
    public class SeaShenzhenPalletDeliveryShipmentQueryRequest
    {
        /// <summary>
        /// 託運單號清單，以換行分隔多筆。
        /// </summary>
        public string JetfSerialList { get; set; }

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
