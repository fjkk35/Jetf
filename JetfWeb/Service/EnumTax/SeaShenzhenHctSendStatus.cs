using System.ComponentModel;

namespace Service.EnumTax
{
    /// <summary>
    /// 新遞託運資料傳送新竹物流狀態。
    /// </summary>
    public enum SeaShenzhenHctSendStatus
    {
        /// <summary>
        /// 已傳送成功。
        /// </summary>
        [Description("成功")]
        Success = 1,

        /// <summary>
        /// 已傳送但尚未成功。
        /// </summary>
        [Description("失敗")]
        Failed = 2,

        /// <summary>
        /// 尚未傳送。
        /// </summary>
        [Description("未傳送")]
        NotSent = 3,
    }
}
