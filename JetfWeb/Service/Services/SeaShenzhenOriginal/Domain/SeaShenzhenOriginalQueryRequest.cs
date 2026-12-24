namespace Service.Services.SeaShenzhenOriginal.Domain
{
    /// <summary>
    /// 新遞託運資料查詢條件。
    /// </summary>
    public class SeaShenzhenOriginalQueryRequest
    {
        /// <summary>
        /// 資料日期起。
        /// </summary>
        public string DataDateStart { get; set; }

        /// <summary>
        /// 資料日期迄。
        /// </summary>
        public string DataDateEnd { get; set; }

        public string TrackingNo { get; set; }

        public string BlNo { get; set; }

        public string OrderNo { get; set; }

        public string JetfSerial { get; set; }

        public string Importer { get; set; }

        public string ImporterPhone { get; set; }

        /// <summary>
        /// 稅金支付方式代碼。
        /// </summary>
        public string TaxPayment { get; set; }

        /// <summary>
        /// 報關行資料類型代碼。
        /// </summary>
        public string DataType { get; set; }

        /// <summary>
        /// 傳送新竹物流狀態代碼；空白為全部。
        /// </summary>
        public string HctSendStatus { get; set; }

        /// <summary>
        /// 新竹物流貨件是否結案；null 為全部，有值時只查新竹物流配送的資料。
        /// </summary>
        public bool? IsHctClosed { get; set; }

        /// <summary>
        /// 發送日期起。
        /// </summary>
        public string ShipDateStart { get; set; }

        /// <summary>
        /// 發送日期迄，包含當天。
        /// </summary>
        public string ShipDateEnd { get; set; }

        /// <summary>
        /// 是否只查沒有發送日期的資料；勾選時不套用發送日期起迄。
        /// </summary>
        public bool NoShipDate { get; set; }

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