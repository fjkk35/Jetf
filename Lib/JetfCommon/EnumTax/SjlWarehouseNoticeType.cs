using System.ComponentModel;

namespace Service.EnumTax
{
    /// <summary>
    /// 回傳給捷利的倉庫作業通知種類。
    /// </summary>
    public enum SjlWarehouseNoticeType : byte
    {
        /// <summary>
        /// 入庫通知
        /// </summary>
        [Description("入庫通知")]
        Inbound = 1,

        /// <summary>
        /// 出庫通知
        /// </summary>
        [Description("出庫通知")]
        Outbound = 2,

        /// <summary>
        /// 取消出庫通知
        /// </summary>
        [Description("取消出庫通知")]
        CancelOutbound = 3
    }
}
