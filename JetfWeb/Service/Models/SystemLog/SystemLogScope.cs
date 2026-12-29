using System;
using System.Threading;

namespace Service.Models.SystemLog
{
    /// <summary>一次操作或排程的共用資訊，期間寫入的錯誤都會帶上相同編號。</summary>
    public sealed class SystemLogScope
    {
        private int _errorCount;

        /// <summary>操作編號。</summary>
        public string RequestId { get; } = Guid.NewGuid().ToString("N").Substring(0, 12);

        /// <summary>登入帳號；未登入時為 null。</summary>
        public string User { get; set; }

        /// <summary>網址路徑。</summary>
        public string Path { get; set; }

        /// <summary>排程名稱。</summary>
        public string Job { get; set; }

        /// <summary>期間寫入的錯誤筆數。操作與排程多半自行攔截例外，用這個數字判斷是否真的成功。</summary>
        public int ErrorCount => _errorCount;

        /// <summary>錯誤筆數的說明；沒有錯誤時為 null。</summary>
        public string ErrorText => ErrorCount > 0 ? $"執行期間有 {ErrorCount} 筆錯誤" : null;

        /// <summary>記下發生一筆錯誤。</summary>
        public void AddError() => Interlocked.Increment(ref _errorCount);
    }
}
