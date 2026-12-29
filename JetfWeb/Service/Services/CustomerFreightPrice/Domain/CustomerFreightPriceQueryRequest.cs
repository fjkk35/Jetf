using Service.EnumTax;

namespace Service.Services.CustomerFreightPrice.Domain
{
    /// <summary>
    /// 客戶運價查詢條件，空白的條件不限制。
    /// </summary>
    public sealed class CustomerFreightPriceQueryRequest
    {
        /// <summary>
        /// 客戶類型，SEA 海運或 AIR 空運。
        /// </summary>
        public string CustType { get; set; }

        /// <summary>
        /// 客戶代號。
        /// </summary>
        public string CustCode { get; set; }

        /// <summary>
        /// 供應商。
        /// </summary>
        public FreightSupplier? Supplier { get; set; }

        /// <summary>
        /// 作業類型。
        /// </summary>
        public FreightJobType? JobType { get; set; }
    }
}
