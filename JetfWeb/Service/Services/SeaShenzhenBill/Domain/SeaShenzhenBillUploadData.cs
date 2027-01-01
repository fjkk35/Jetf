using Service.Data;
using System.Collections.Generic;

namespace Service.Services.SeaShenzhenBill.Domain
{
    /// <summary>
    /// 新遞帳單上傳檔的讀取結果。
    /// </summary>
    public sealed class SeaShenzhenBillUploadData
    {
        /// <summary>
        /// 檢查通過的請款明細，順序與 Excel 相同。
        /// </summary>
        public List<SeaShenzhenHctBillEntity> Bills { get; } = new List<SeaShenzhenHctBillEntity>();

        /// <summary>
        /// 檢查未通過的列，依列號排序；有任何一列時整份檔案不寫入。
        /// </summary>
        public List<SeaShenzhenBillUploadError> Errors { get; set; } = new List<SeaShenzhenBillUploadError>();
    }
}
