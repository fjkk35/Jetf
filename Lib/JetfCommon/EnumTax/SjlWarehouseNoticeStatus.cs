using System.ComponentModel;

namespace Service.EnumTax
{
    /// <summary>
    /// 捷利倉庫通知的傳送狀態。
    /// </summary>
    public enum SjlWarehouseNoticeStatus : byte
    {
        /// <summary>
        /// 待傳送，包含逾時或捷利系統錯誤而等待重送
        /// </summary>
        [Description("待傳送")]
        Pending = 0,

        /// <summary>
        /// 捷利已接收
        /// </summary>
        [Description("已接收")]
        Success = 1,

        /// <summary>
        /// 資料不完整、捷利拒收或達到傳送上限，資料修正前不再傳送
        /// </summary>
        [Description("失敗")]
        Failed = 2
    }
}
