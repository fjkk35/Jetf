namespace Service.Services.CustomerFreightPrice.Domain
{
    /// <summary>
    /// 櫃務費的一筆紀錄。
    /// </summary>
    public sealed class CustomerContainerFeeItem : CustomerFeeItem
    {
        /// <summary>
        /// 每一櫃的費用。
        /// </summary>
        public decimal FeePerContainer { get; set; }
    }
}
