using System;

namespace Service.Services.CoupangReportForm
{
    /// <summary>
    /// Coupang 報表中用於查詢與回填的資料列。
    /// </summary>
    internal sealed class CoupangReportRow
    {
        /// <summary>原始資料列索引。</summary>
        public int RowIndex { get; set; }

        /// <summary>用來查詢報表欄位的 INVOICEID。</summary>
        public string InvoiceId { get; set; }

        /// <summary>原始 CCOUT 出艙時間欄位內容。</summary>
        public string Ccout { get; set; }

        /// <summary>查得的 CCOUT 出艙時間。</summary>
        public DateTime? CcoutTime { get; set; }

        /// <summary>報表是否有 NCC 切結書時間欄位且該列為空白。</summary>
        public bool NeedsNccApprovalTime { get; set; }

        /// <summary>查得的 NCC 切結書時間。</summary>
        public DateTime? NccApprovalTime { get; set; }

        /// <summary>收件人姓名。</summary>
        public string Name { get; set; }

        /// <summary>收件人電話。</summary>
        public string Phone { get; set; }
    }
}
