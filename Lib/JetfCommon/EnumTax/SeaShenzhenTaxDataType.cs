using Service.Extensions;
using System.ComponentModel;

namespace Service.EnumTax
{
    /// <summary>
    /// 新遞深圳稅單資料來源報關行。
    /// 上傳託運資料時接受 Description 與 Alias（簡體寫法）的名稱。
    /// </summary>
    public enum SeaShenzhenTaxDataType
    {
        /// <summary>
        /// 捷豐
        /// </summary>
        [Description("捷豐")]
        [Alias("捷丰")]
        Jetf = 1,

        /// <summary>
        /// -新遞。
        /// </summary>
        [Description("新遞")]
        Shenzhen = 2,

        /// <summary>
        /// 億光行。
        /// </summary>
        [Description("億光行")]
        [Alias("亿光行")]
        Yiguang = 3,

        /// <summary>
        /// 祥和。
        /// </summary>
        [Description("祥和")]
        Xianghe = 4,

        /// <summary>
        /// 九龍。
        /// </summary>
        [Description("九龍")]
        [Alias("九龙")]
        Jiulong = 5,
    }
}
