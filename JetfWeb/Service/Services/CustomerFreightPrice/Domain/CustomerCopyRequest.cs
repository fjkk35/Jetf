using System.Collections.Generic;

namespace Service.Services.CustomerFreightPrice.Domain
{
    /// <summary>
    /// 將一個客戶的運價與費用複製給其他客戶的輸入資料。
    /// </summary>
    public sealed class CustomerCopyRequest
    {
        /// <summary>
        /// 要複製的運價識別碼。
        /// </summary>
        public List<int> PriceIds { get; set; }

        /// <summary>
        /// 要複製的作業服務費識別碼。
        /// </summary>
        public List<int> ServiceFeeIds { get; set; }

        /// <summary>
        /// 要複製的代收手續費識別碼。
        /// </summary>
        public List<int> CodFeeIds { get; set; }

        /// <summary>
        /// 要複製的櫃務費識別碼。
        /// </summary>
        public List<int> ContainerFeeIds { get; set; }

        /// <summary>
        /// 要複製到的客戶。
        /// </summary>
        public List<CustomerCopyTarget> Targets { get; set; }
    }
}
