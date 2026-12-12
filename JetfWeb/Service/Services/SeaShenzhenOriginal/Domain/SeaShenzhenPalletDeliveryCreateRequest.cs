namespace Service.Services.SeaShenzhenOriginal.Domain
{
    /// <summary>
    /// 新增轉棧板配送的輸入資料；金額以文字接收，由服務端驗證格式。
    /// </summary>
    public class SeaShenzhenPalletDeliveryCreateRequest
    {
        /// <summary>
        /// 派送單號，需存在於新遞託運資料的託運單號。
        /// </summary>
        public string JetfSerial { get; set; }

        /// <summary>
        /// 新竹物流棧板費。
        /// </summary>
        public string HctPalletFeeText { get; set; }

        /// <summary>
        /// 新遞同意棧板費。
        /// </summary>
        public string ShenzhenAgreedPalletFeeText { get; set; }

        /// <summary>
        /// 新竹代收金額。
        /// </summary>
        public string CodText { get; set; }
    }
}
