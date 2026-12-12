namespace Service.Services.SeaShenzhenOriginal.Domain
{
    /// <summary>
    /// 貨件轉棧板配送查詢列資料，欄位與上傳託運資料相同並加上棧板費。
    /// </summary>
    public class SeaShenzhenPalletDeliveryShipmentRow
    {
        /// <summary>
        /// 託運資料主鍵。
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// 報關號碼。
        /// </summary>
        public string TrackingNo { get; set; }

        /// <summary>
        /// 提單號碼。
        /// </summary>
        public string BlNo { get; set; }

        /// <summary>
        /// 訂單編號。
        /// </summary>
        public string OrderNo { get; set; }

        /// <summary>
        /// 託運單號(條碼號)。
        /// </summary>
        public string JetfSerial { get; set; }

        /// <summary>
        /// 廠商交易時間。
        /// </summary>
        public string TransTimeText { get; set; }

        /// <summary>
        /// 寄件通路。
        /// </summary>
        public string TransName { get; set; }

        /// <summary>
        /// 收件人姓名。
        /// </summary>
        public string Importer { get; set; }

        /// <summary>
        /// 收件門市代碼或地址，含配送備註。
        /// </summary>
        public string ImporterAddress { get; set; }

        /// <summary>
        /// 收件人手機或電話。
        /// </summary>
        public string ImporterPhone { get; set; }

        /// <summary>
        /// 商品名稱。
        /// </summary>
        public string ItemName { get; set; }

        /// <summary>
        /// 代收金額。
        /// </summary>
        public double? Cc { get; set; }

        /// <summary>
        /// 數量。
        /// </summary>
        public int? Quantity { get; set; }

        /// <summary>
        /// 材積。
        /// </summary>
        public decimal? Volume { get; set; }

        /// <summary>
        /// 重量。
        /// </summary>
        public decimal Gw { get; set; }

        /// <summary>
        /// 備註。
        /// </summary>
        public string Memo { get; set; }

        /// <summary>
        /// 認領人。
        /// </summary>
        public string Claimant { get; set; }

        /// <summary>
        /// 稅金支付方式。
        /// </summary>
        public string TaxPayment { get; set; }

        /// <summary>
        /// 棧板費，取最新一筆轉棧板配送紀錄的新竹代收金額。
        /// </summary>
        public int PalletFee { get; set; }
    }
}
