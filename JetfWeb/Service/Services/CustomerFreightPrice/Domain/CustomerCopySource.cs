using System.Collections.Generic;

namespace Service.Services.CustomerFreightPrice.Domain
{
    /// <summary>
    /// 一個客戶可以複製的運價與費用，包含已過期的。
    /// </summary>
    public sealed class CustomerCopySource
    {
        /// <summary>
        /// 運價與全部明細。
        /// </summary>
        public List<CustomerFreightPriceItem> Prices { get; set; }

        /// <summary>
        /// 作業服務費。
        /// </summary>
        public List<CustomerServiceFeeItem> ServiceFees { get; set; }

        /// <summary>
        /// 代收手續費。
        /// </summary>
        public List<CustomerCodFeeItem> CodFees { get; set; }

        /// <summary>
        /// 櫃務費。
        /// </summary>
        public List<CustomerContainerFeeItem> ContainerFees { get; set; }
    }
}
