using System.ComponentModel;

namespace Service.EnumTax
{
    /// <summary>
    /// 客戶運價計費重量的進位方式。
    /// </summary>
    public enum FreightWeightRounding
    {
        /// <summary>
        /// 無條件進位。
        /// </summary>
        [Description("無條件進位")]
        Ceiling = 1,

        /// <summary>
        /// 四捨五入。
        /// </summary>
        [Description("四捨五入")]
        Round = 2,

        /// <summary>
        /// 無條件捨去。
        /// </summary>
        [Description("無條件捨去")]
        Floor = 3
    }
}
