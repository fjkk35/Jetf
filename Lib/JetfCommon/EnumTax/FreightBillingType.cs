using System.ComponentModel;

namespace Service.EnumTax
{
    /// <summary>
    /// 客戶運價的計費類型。
    /// </summary>
    public enum FreightBillingType
    {
        /// <summary>
        /// 以入庫時的重量計費。
        /// </summary>
        [Description("依入庫重量")]
        InboundWeight = 1
    }
}
