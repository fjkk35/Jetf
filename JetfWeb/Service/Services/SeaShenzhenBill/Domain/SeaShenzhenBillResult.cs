using System.Collections.Generic;

namespace Service.Services.SeaShenzhenBill.Domain
{
    /// <summary>
    /// 新遞帳單上傳並產生帳單的結果。
    /// </summary>
    public sealed class SeaShenzhenBillResult
    {
        /// <summary>
        /// 帳單 Excel。
        /// </summary>
        public byte[] File { get; set; }

        /// <summary>
        /// 新增的請款明細筆數。
        /// </summary>
        public int InsertCount { get; set; }

        /// <summary>
        /// 明細表號已存在而更新的筆數。
        /// </summary>
        public int UpdateCount { get; set; }

        /// <summary>
        /// 帳單已產生，但需要使用者確認的請款明細，例如沒有適用的運價。
        /// </summary>
        public List<SeaShenzhenBillWarning> Warnings { get; set; }
    }
}
