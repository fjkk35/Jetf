using System.ComponentModel;

namespace Service.EnumTax
{
    /// <summary>
    /// 客戶運價的作業類型。
    /// </summary>
    public enum FreightJobType
    {
        /// <summary>
        /// 派送。
        /// </summary>
        [Description("派送")]
        Delivery = 1,

        /// <summary>
        /// 清關。
        /// </summary>
        [Description("清關")]
        Clearance = 2
    }
}
