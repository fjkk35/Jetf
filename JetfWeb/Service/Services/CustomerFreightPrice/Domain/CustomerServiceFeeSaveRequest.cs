namespace Service.Services.CustomerFreightPrice.Domain
{
    /// <summary>
    /// 新增或修改作業服務費的輸入資料。
    /// </summary>
    public sealed class CustomerServiceFeeSaveRequest : CustomerFeeSaveRequest
    {
        /// <summary>
        /// 作業服務費百分比，3 代表 3%。
        /// </summary>
        public decimal? Rate { get; set; }
    }
}
