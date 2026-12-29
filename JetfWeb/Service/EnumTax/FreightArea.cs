using System.ComponentModel;

namespace Service.EnumTax
{
    /// <summary>
    /// 客戶運價的配送地區。
    /// </summary>
    public enum FreightArea
    {
        /// <summary>
        /// 北部。
        /// </summary>
        [Description("北")]
        North = 1,

        /// <summary>
        /// 中部。
        /// </summary>
        [Description("中")]
        Central = 2,

        /// <summary>
        /// 南部。
        /// </summary>
        [Description("南")]
        South = 3,

        /// <summary>
        /// 東部。
        /// </summary>
        [Description("東")]
        East = 4,

        /// <summary>
        /// 離島。
        /// </summary>
        [Description("離島")]
        OuterIslands = 5
    }
}
