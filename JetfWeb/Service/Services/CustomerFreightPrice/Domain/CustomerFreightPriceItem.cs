using System.Collections.Generic;

namespace Service.Services.CustomerFreightPrice.Domain
{
    /// <summary>
    /// 客戶運價的查詢結果，也作為修改視窗的內容。選項代碼為列舉名稱，與下拉選單的值相同。
    /// </summary>
    public sealed class CustomerFreightPriceItem
    {
        /// <summary>
        /// 客戶運價識別碼，也是畫面上的運價編號。
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// 客戶類型代碼。
        /// </summary>
        public string CustType { get; set; }

        /// <summary>
        /// 客戶類型名稱。
        /// </summary>
        public string CustTypeName { get; set; }

        /// <summary>
        /// 客戶代號。
        /// </summary>
        public string CustCode { get; set; }

        /// <summary>
        /// 客戶名稱；客戶主檔查不到時為空。
        /// </summary>
        public string CustName { get; set; }

        /// <summary>
        /// 供應商代碼。
        /// </summary>
        public string Supplier { get; set; }

        /// <summary>
        /// 供應商名稱。
        /// </summary>
        public string SupplierName { get; set; }

        /// <summary>
        /// 作業類型代碼。
        /// </summary>
        public string JobType { get; set; }

        /// <summary>
        /// 作業類型名稱。
        /// </summary>
        public string JobTypeName { get; set; }

        /// <summary>
        /// 計費類型代碼。
        /// </summary>
        public string BillingType { get; set; }

        /// <summary>
        /// 計費類型名稱。
        /// </summary>
        public string BillingTypeName { get; set; }

        /// <summary>
        /// 重量進位方式代碼。
        /// </summary>
        public string WeightRounding { get; set; }

        /// <summary>
        /// 重量進位方式名稱。
        /// </summary>
        public string WeightRoundingName { get; set; }

        /// <summary>
        /// 重量小數位數。
        /// </summary>
        public int WeightDecimals { get; set; }

        /// <summary>
        /// 運價開始日期，yyyy-MM-dd。
        /// </summary>
        public string StartDate { get; set; }

        /// <summary>
        /// 運價結束日期，yyyy-MM-dd。
        /// </summary>
        public string EndDate { get; set; }

        /// <summary>
        /// 客戶全部的作業服務費，日期由新到舊；沒有設定時為空清單。
        /// </summary>
        public List<CustomerServiceFeeItem> ServiceFees { get; set; }

        /// <summary>
        /// 客戶全部的代收手續費，日期由新到舊；沒有設定時為空清單。
        /// </summary>
        public List<CustomerCodFeeItem> CodFees { get; set; }

        /// <summary>
        /// 客戶全部的櫃務費，日期由新到舊；沒有設定時為空清單。
        /// </summary>
        public List<CustomerContainerFeeItem> ContainerFees { get; set; }

        /// <summary>
        /// 各地區、重量段的運價，依地區與重量排序。
        /// </summary>
        public List<CustomerFreightPriceDetailItem> Details { get; set; }
    }
}
