using System;

namespace Service.Services.CustomerFreightPrice.Domain
{
    /// <summary>
    /// 新增或修改客戶費用的共用輸入資料。
    /// </summary>
    public abstract class CustomerFeeSaveRequest
    {
        /// <summary>
        /// 費用識別碼；新增時為空。
        /// </summary>
        public int? Id { get; set; }

        /// <summary>
        /// 客戶類型，SEA 海運或 AIR 空運。
        /// </summary>
        public string CustType { get; set; }

        /// <summary>
        /// 客戶代號。
        /// </summary>
        public string CustCode { get; set; }

        /// <summary>
        /// 運價開始日期。
        /// </summary>
        public DateTime? StartDate { get; set; }

        /// <summary>
        /// 運價結束日期，包含當天。
        /// </summary>
        public DateTime? EndDate { get; set; }
    }
}
