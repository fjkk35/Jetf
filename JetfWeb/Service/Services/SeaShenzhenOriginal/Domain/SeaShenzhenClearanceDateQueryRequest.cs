using System;

namespace Service.Services.SeaShenzhenOriginal.Domain
{
    /// <summary>
    /// 新遞主號清關日期查詢條件。
    /// </summary>
    public class SeaShenzhenClearanceDateQueryRequest
    {
        /// <summary>匯入日期起。</summary>
        public DateTime? DataDateStart { get; set; }

        /// <summary>匯入日期迄。</summary>
        public DateTime? DataDateEnd { get; set; }

        /// <summary>清關日期起。</summary>
        public DateTime? ClearanceDateStart { get; set; }

        /// <summary>清關日期迄。</summary>
        public DateTime? ClearanceDateEnd { get; set; }

        /// <summary>是否已填清關日期，空值表示全部。</summary>
        public bool? HasClearanceDate { get; set; }

        /// <summary>頁碼，從 1 開始。</summary>
        public int PageIndex { get; set; } = 1;

        /// <summary>每頁筆數。</summary>
        public int PageSize { get; set; } = 10;
    }
}
