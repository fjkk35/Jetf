namespace Service.Services.CustomerFreightPrice.Domain
{
    /// <summary>
    /// 客戶運價明細的查詢結果。
    /// </summary>
    public sealed class CustomerFreightPriceDetailItem
    {
        /// <summary>
        /// 地區代碼；不分地區時為空。
        /// </summary>
        public string Area { get; set; }

        /// <summary>
        /// 地區名稱；不分地區時為空。
        /// </summary>
        public string AreaName { get; set; }

        /// <summary>
        /// 重量段起（KG）。
        /// </summary>
        public decimal WeightFrom { get; set; }

        /// <summary>
        /// 重量段止（KG）。
        /// </summary>
        public decimal WeightTo { get; set; }

        /// <summary>
        /// 續重起（KG）。
        /// </summary>
        public decimal ExtraWeightFrom { get; set; }

        /// <summary>
        /// 基本運費。
        /// </summary>
        public decimal BaseFee { get; set; }

        /// <summary>
        /// 續重KG。
        /// </summary>
        public decimal ExtraWeightUnit { get; set; }

        /// <summary>
        /// 加價。
        /// </summary>
        public decimal ExtraFee { get; set; }
    }
}
