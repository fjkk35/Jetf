using System.Collections.Generic;

namespace Service.Models.AiAssistant
{
    /// <summary>
    /// 含個資的查詢結果。資料不提供給 AI，由後端直接傳給畫面以表格顯示。
    /// </summary>
    public sealed class AiResultTable
    {
        /// <summary>
        /// 欄位名稱。
        /// </summary>
        public List<string> Columns { get; set; } = new List<string>();

        /// <summary>
        /// 資料列，每個值都已轉成顯示用的文字。
        /// </summary>
        public List<string[]> Rows { get; set; } = new List<string[]>();

        /// <summary>
        /// 實際結果是否超過筆數上限而只顯示一部分。
        /// </summary>
        public bool IsTruncated { get; set; }
    }
}
