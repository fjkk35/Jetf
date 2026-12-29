using System.Collections.Generic;

namespace Service.Services.CustomerFreightPrice.Domain
{
    /// <summary>
    /// 複製給其他客戶的結果。
    /// </summary>
    public sealed class CustomerCopyResult
    {
        /// <summary>
        /// 已複製的筆數，每個客戶分開計算。
        /// </summary>
        public int CopiedCount { get; set; }

        /// <summary>
        /// 因日期重疊而沒有複製的資料。
        /// </summary>
        public List<CustomerCopySkippedItem> Skipped { get; set; } = new List<CustomerCopySkippedItem>();
    }
}
