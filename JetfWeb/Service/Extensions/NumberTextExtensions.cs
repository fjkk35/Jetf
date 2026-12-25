using System.Globalization;

namespace Service.Extensions
{
    /// <summary>小數轉成文字的共用規則。</summary>
    public static class NumberTextExtensions
    {
        /// <summary>
        /// 小數轉成文字，最多保留 15 位有效數字，與 Excel 顯示的內容相同。
        /// 直接呼叫 ToString() 會輸出完整精度，例如 0.1 + 0.2 會變成 0.30000000000000004。
        /// </summary>
        /// <param name="value">要轉換的數字。</param>
        /// <returns>數字文字。</returns>
        public static string ToNumberText(this double value)
        {
            return value == 0 ? "0" : value.ToString("G15", CultureInfo.InvariantCulture);
        }
    }
}
