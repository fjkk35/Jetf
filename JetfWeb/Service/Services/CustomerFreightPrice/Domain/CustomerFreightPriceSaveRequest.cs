using Service.EnumTax;
using System;
using System.Collections.Generic;

namespace Service.Services.CustomerFreightPrice.Domain
{
    /// <summary>
    /// 新增或修改客戶運價的輸入資料。
    /// </summary>
    public sealed class CustomerFreightPriceSaveRequest
    {
        /// <summary>
        /// 客戶運價識別碼；新增時為空。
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
        /// 供應商。
        /// </summary>
        public FreightSupplier? Supplier { get; set; }

        /// <summary>
        /// 作業類型。
        /// </summary>
        public FreightJobType? JobType { get; set; }

        /// <summary>
        /// 計費類型。
        /// </summary>
        public FreightBillingType? BillingType { get; set; }

        /// <summary>
        /// 重量進位方式。
        /// </summary>
        public FreightWeightRounding? WeightRounding { get; set; }

        /// <summary>
        /// 重量小數位數。
        /// </summary>
        public int? WeightDecimals { get; set; }

        /// <summary>
        /// 運價開始日期。
        /// </summary>
        public DateTime? StartDate { get; set; }

        /// <summary>
        /// 運價結束日期，包含當天。
        /// </summary>
        public DateTime? EndDate { get; set; }

        /// <summary>
        /// 各地區、重量段的運價。
        /// </summary>
        public List<CustomerFreightPriceDetailRequest> Details { get; set; }
    }
}
