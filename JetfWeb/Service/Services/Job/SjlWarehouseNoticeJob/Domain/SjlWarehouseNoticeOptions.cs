namespace Service.Services.Job.SjlWarehouseNoticeJob.Domain
{
    /// <summary>
    /// 捷利倉庫通知排程的設定，由網站啟動時建立。
    /// </summary>
    public sealed class SjlWarehouseNoticeOptions
    {
        /// <summary>
        /// 捷利核發的 API 金鑰；空白時不傳送。
        /// </summary>
        public string ApiKey { get; set; }
    }
}
