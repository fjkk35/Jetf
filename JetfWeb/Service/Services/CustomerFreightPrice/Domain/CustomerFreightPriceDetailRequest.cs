using Service.EnumTax;

namespace Service.Services.CustomerFreightPrice.Domain
{
    /// <summary>
    /// 客戶運價明細的輸入資料。重量段起由系統推算，不接收輸入。
    /// </summary>
    public sealed class CustomerFreightPriceDetailRequest
    {
        /// <summary>
        /// 地區；空白代表不分地區。
        /// </summary>
        public FreightArea? Area { get; set; }

        /// <summary>
        /// 重量段止（KG）。
        /// </summary>
        public decimal? WeightTo { get; set; }

        /// <summary>
        /// 續重起（KG）。
        /// </summary>
        public decimal? ExtraWeightFrom { get; set; }

        /// <summary>
        /// 基本運費。
        /// </summary>
        public decimal? BaseFee { get; set; }

        /// <summary>
        /// 續重KG。
        /// </summary>
        public decimal? ExtraWeightUnit { get; set; }

        /// <summary>
        /// 加價。
        /// </summary>
        public decimal? ExtraFee { get; set; }
    }
}
