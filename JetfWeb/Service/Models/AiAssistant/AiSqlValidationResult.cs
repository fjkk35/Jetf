using System.Collections.Generic;

namespace Service.Models.AiAssistant
{
    /// <summary>
    /// SQL 檢查結果。
    /// </summary>
    public sealed class AiSqlValidationResult
    {
        /// <summary>
        /// 不允許執行的原因；可以執行時為 null。
        /// </summary>
        public string Error { get; set; }

        /// <summary>
        /// 查詢輸出是否可能含有個資（SELECT 清單用到個資欄位或使用 *）。
        /// </summary>
        public bool ContainsPersonalData { get; set; }

        /// <summary>
        /// SELECT 清單中用到的個資欄位名稱；使用 * 時為「*」。
        /// </summary>
        public List<string> PersonalColumns { get; set; } = new List<string>();
    }
}
