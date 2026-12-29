namespace Service.Services.CustomerFreightPrice.Domain
{
    /// <summary>
    /// 要複製到的客戶。
    /// </summary>
    public sealed class CustomerCopyTarget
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
        /// 客戶名稱，由後端依客戶主檔填入。
        /// </summary>
        public string CustName { get; set; }
    }
}
