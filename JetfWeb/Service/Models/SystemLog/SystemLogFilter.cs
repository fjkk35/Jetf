using System;

namespace Service.Models.SystemLog
{
    /// <summary>查詢系統紀錄的條件；沒有設定的條件不限制。</summary>
    public sealed class SystemLogFilter
    {
        /// <summary>開始時間（含）。</summary>
        public DateTime From { get; set; }

        /// <summary>結束時間（不含）。</summary>
        public DateTime To { get; set; }

        /// <summary>種類。</summary>
        public string Type { get; set; }

        /// <summary>等級；Error 包含 Fatal。</summary>
        public string Level { get; set; }

        /// <summary>結果。</summary>
        public string Result { get; set; }

        /// <summary>登入帳號，需完全相同。</summary>
        public string User { get; set; }

        /// <summary>網址路徑或功能名稱的一部分。</summary>
        public string Path { get; set; }

        /// <summary>任何欄位包含的文字，包含畫面送出的參數。</summary>
        public string Keyword { get; set; }

        /// <summary>操作編號。</summary>
        public string RequestId { get; set; }

        /// <summary>耗時至少幾毫秒。</summary>
        public long? MinCostMs { get; set; }
    }
}
