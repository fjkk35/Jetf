using System;

namespace Service.Services.CustomerFreightPrice
{
    /// <summary>
    /// 客戶運價與依客戶設定的費用共用的輸入檢查，未通過時拋出帶有說明的 ArgumentException。
    /// </summary>
    internal static class FreightInputCheck
    {
        /// <summary>
        /// 金額的小數位數上限，與資料表欄位相同。
        /// </summary>
        public const int AmountDecimals = 2;

        /// <summary>
        /// 重量與金額可輸入的最大值。
        /// </summary>
        private const decimal MaxAmount = 99999999m;

        /// <summary>
        /// 條件必須成立。
        /// </summary>
        /// <param name="condition">必須成立的條件。</param>
        /// <param name="message">不成立時的說明。</param>
        public static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new ArgumentException(message);
            }
        }

        /// <summary>
        /// 數字必填，並檢查範圍與小數位數。
        /// </summary>
        /// <param name="value">重量或金額。</param>
        /// <param name="decimals">小數位數上限。</param>
        /// <param name="name">說明中顯示的欄位名稱。</param>
        public static void RequireAmount(decimal? value, int decimals, string name)
        {
            Require(value.HasValue, $"{name}請輸入數字");
            Require(value >= 0 && value <= MaxAmount, $"{name}必須介於 0 到 {MaxAmount:#,0}");
            Require(decimal.Round(value.Value, decimals) == value, decimals == 0 ? $"{name}必須是整數" : $"{name}最多 {decimals} 位小數");
        }

        /// <summary>
        /// 起迄日期必填，結束日期不可早於開始日期。
        /// </summary>
        /// <param name="startDate">運價開始日期。</param>
        /// <param name="endDate">運價結束日期。</param>
        public static void RequirePeriod(DateTime? startDate, DateTime? endDate)
        {
            Require(startDate.HasValue, "請選擇運價開始日期");
            Require(endDate.HasValue, "請選擇運價結束日期");
            Require(endDate >= startDate, "運價結束日期不可早於運價開始日期");
        }
    }
}
