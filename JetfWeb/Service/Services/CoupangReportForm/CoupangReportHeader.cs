namespace Service.Services.CoupangReportForm
{
    /// <summary>
    /// Coupang 報表的表頭與欄位位置。
    /// </summary>
    internal sealed class CoupangReportHeader
    {
        /// <summary>表頭列索引。</summary>
        public int HeaderRowIndex { get; set; }

        /// <summary>INVOICEID 欄位索引。</summary>
        public int InvoiceIdColumn { get; set; }

        /// <summary>CCOUT 出艙時間欄位索引。</summary>
        public int CcoutColumn { get; set; }

        /// <summary>NCC 切結書時間欄位索引。</summary>
        public int NccApprovalTimeColumn { get; set; }

        /// <summary>姓名欄位索引。</summary>
        public int NameColumn { get; set; }

        /// <summary>電話欄位索引。</summary>
        public int PhoneColumn { get; set; }
    }
}
