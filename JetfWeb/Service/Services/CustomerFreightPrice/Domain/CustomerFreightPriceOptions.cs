using Service.Models;
using Service.Services.ReconciliationCustomerSelection.Domain;
using System.Collections.Generic;

namespace Service.Services.CustomerFreightPrice.Domain
{
    /// <summary>
    /// 客戶運價畫面的下拉選項。
    /// </summary>
    public sealed class CustomerFreightPriceOptions
    {
        /// <summary>
        /// 海運與空運客戶。
        /// </summary>
        public List<ReconciliationCustomerOption> Customers { get; set; }

        /// <summary>
        /// 供應商。
        /// </summary>
        public List<OptionModel> Suppliers { get; set; }

        /// <summary>
        /// 作業類型。
        /// </summary>
        public List<OptionModel> JobTypes { get; set; }

        /// <summary>
        /// 計費類型。
        /// </summary>
        public List<OptionModel> BillingTypes { get; set; }

        /// <summary>
        /// 重量進位方式。
        /// </summary>
        public List<OptionModel> WeightRoundings { get; set; }

        /// <summary>
        /// 重量小數位數。
        /// </summary>
        public List<int> WeightDecimals { get; set; }

        /// <summary>
        /// 地區。
        /// </summary>
        public List<OptionModel> Areas { get; set; }
    }
}
