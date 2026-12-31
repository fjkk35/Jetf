namespace Service.Services.Job.SjlJob.Domain
{
    /// <summary>
    /// 金祥富稅金作業執行結果
    /// </summary>
    public class JhfTaxExecutionResultModel
    {
        /// <summary>
        /// 是否成功
        /// </summary>
        public bool IsSuccess { get; set; }

        /// <summary>
        /// 寫入 JhfTaxResponse 的代碼；0 表示傳送成功，失敗時為 API 或業務代碼，沒有代碼時為 null
        /// </summary>
        public string Code { get; set; }

        /// <summary>
        /// API 回傳訊息
        /// </summary>
        public string Message { get; set; }
    }
}