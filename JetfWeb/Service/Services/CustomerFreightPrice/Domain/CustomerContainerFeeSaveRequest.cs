namespace Service.Services.CustomerFreightPrice.Domain
{
    /// <summary>
    /// 新增或修改櫃務費的輸入資料。
    /// </summary>
    public sealed class CustomerContainerFeeSaveRequest : CustomerFeeSaveRequest
    {
        /// <summary>
        /// 每一櫃的費用。
        /// </summary>
        public decimal? FeePerContainer { get; set; }
    }
}
