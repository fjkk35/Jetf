namespace Service.Services.CustomerFreightPrice.Domain
{
    /// <summary>
    /// 作業服務費的一筆紀錄。
    /// </summary>
    public sealed class CustomerServiceFeeItem : CustomerFeeItem
    {
        /// <summary>
        /// 作業服務費百分比，3 代表 3%。
        /// </summary>
        public decimal Rate { get; set; }
    }
}
