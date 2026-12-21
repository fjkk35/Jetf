using System.Collections.Generic;

namespace Service.Models.AiAssistant
{
    /// <summary>
    /// AI 助手執行一次 SELECT 查詢的結果。
    /// </summary>
    public sealed class AiQueryResult
    {
        /// <summary>
        /// 欄位名稱，依查詢結果的欄位順序排列。
        /// </summary>
        public List<string> Columns { get; set; } = new List<string>();

        /// <summary>
        /// 資料列，每個值都已轉成顯示用的文字，NULL 以 "NULL" 表示。
        /// </summary>
        public List<string[]> Rows { get; set; } = new List<string[]>();

        /// <summary>
        /// 實際結果是否超過筆數或長度上限而只回傳一部分。
        /// </summary>
        public bool IsTruncated { get; set; }

        /// <summary>
        /// 查詢耗時（毫秒）。
        /// </summary>
        public long ElapsedMilliseconds { get; set; }

        /// <summary>
        /// 結果是否可能含有個資；含個資時不可提供給 AI。
        /// </summary>
        public bool ContainsPersonalData { get; set; }

        /// <summary>
        /// 查詢輸出中用到的個資欄位名稱。
        /// </summary>
        public List<string> PersonalColumns { get; set; } = new List<string>();
    }
}
