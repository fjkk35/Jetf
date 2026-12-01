using System;

namespace Service.Services.CoupangReportForm
{
    /// <summary>
    /// NCC 切結書核准紀錄。
    /// </summary>
    internal sealed class CoupangNccApproval
    {
        /// <summary>分提單號。</summary>
        public string HawbNo { get; set; }

        /// <summary>核准時間。</summary>
        public DateTime ApprovalTime { get; set; }
    }
}
