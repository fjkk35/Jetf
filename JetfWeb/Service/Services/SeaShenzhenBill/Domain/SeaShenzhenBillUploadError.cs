namespace Service.Services.SeaShenzhenBill.Domain
{
    /// <summary>
    /// 新遞帳單上傳檔檢查未通過的一列。
    /// </summary>
    public sealed class SeaShenzhenBillUploadError
    {
        /// <summary>
        /// Excel 列號。
        /// </summary>
        public int RowNo { get; set; }

        /// <summary>
        /// 明細表號。
        /// </summary>
        public string JetfSerial { get; set; }

        /// <summary>
        /// 失敗原因，多個原因以分號分隔。
        /// </summary>
        public string FailReason { get; set; }
    }
}
