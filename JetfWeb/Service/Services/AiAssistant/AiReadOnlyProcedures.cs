using System;
using System.Collections.Generic;
using System.Linq;

namespace Service.Services.AiAssistant
{
    /// <summary>
    /// AI 助手可以執行的唯讀預存程序（jetf.dbo）。
    /// 只列入已確認內容只有 SELECT、不新增修改刪除資料、也不含營收資料的預存程序；
    /// 預存程序內容改變時要重新確認，改成會寫入資料時必須從清單移除。
    /// </summary>
    public static class AiReadOnlyProcedures
    {
        /// <summary>
        /// 預存程序名稱與用途說明（含參數），說明會提供給 AI 選用。
        /// </summary>
        private static readonly IReadOnlyDictionary<string, string> Procedures =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["USP_GetCargoTargetBagNumber"] = "@BagNumber：袋號（併袋前或併袋後皆可）。依併袋紀錄列出同一個併袋袋號的所有原袋號與各自的進出倉時間（貨況查詢的「通關袋號明細」）。",
                ["USP_GetCargoTargetTrackingNo"] = "@BagNumber：分提單號（合併前或合併後皆可）。依合併紀錄列出同一個合併分提單號的所有原分提單號與各自的進出倉時間（貨況查詢的「通關分提單號明細」）。",
                ["USP_GetBatchSearchCargo"] = "@Upload_Ope：上傳帳號，@Upload_Time：上傳時間（需與 BatchSearchCargo2 完全相同）。重新產生某次「批量貨況查詢」的結果；輸出含收件人姓名電話地址。"
            };

        /// <summary>
        /// 輸出含個資欄位的預存程序，結果只顯示給使用者，不提供給 AI。
        /// </summary>
        private static readonly HashSet<string> PersonalDataProcedures = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "USP_GetBatchSearchCargo"
        };

        /// <summary>
        /// 預存程序所在的資料庫。
        /// </summary>
        public const string Database = "jetf";

        /// <summary>
        /// 判斷預存程序是否在允許清單中。
        /// </summary>
        public static bool IsAllowed(string name)
        {
            return !string.IsNullOrEmpty(name) && Procedures.ContainsKey(name);
        }

        /// <summary>
        /// 判斷預存程序的輸出是否含個資。
        /// </summary>
        public static bool ContainsPersonalData(string name)
        {
            return !string.IsNullOrEmpty(name) && PersonalDataProcedures.Contains(name);
        }

        /// <summary>
        /// 允許清單中符合條件的預存程序說明，每行一個；都不符合時回傳空字串。
        /// </summary>
        /// <param name="predicate">依名稱篩選，例如只列出帳號有權限的預存程序。</param>
        public static string Describe(Func<string, bool> predicate)
        {
            return string.Join("\n", Procedures.Where(item => predicate(item.Key)).OrderBy(item => item.Key, StringComparer.Ordinal).Select(item => $"- {Database}.dbo.{item.Key}：{item.Value}"));
        }

        /// <summary>
        /// 允許清單的名稱，用於錯誤訊息。
        /// </summary>
        public static string Names()
        {
            return string.Join("、", Procedures.Keys.OrderBy(name => name, StringComparer.Ordinal));
        }
    }
}
