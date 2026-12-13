namespace Service.Services.SeaShenzhenOriginal.Domain
{
    /// <summary>
    /// 新遞託運到付款調整請求。
    /// </summary>
    public class SeaShenzhenCodAdjustmentRequest
    {
        /// <summary>
        /// 原始託運資料主鍵。
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// 查詢時的託運單號。
        /// </summary>
        public string JetfSerial { get; set; }

        /// <summary>
        /// 查詢時的託運資料版本，用來檢查是否已被其他人修改。
        /// </summary>
        public string Version { get; set; }

        /// <summary>
        /// 新到付款，以原始文字驗證整數格式。
        /// </summary>
        public string CcText { get; set; }
    }
}
