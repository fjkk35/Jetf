namespace Service.Models.SystemLog
{
    /// <summary>系統紀錄的結果。</summary>
    public static class SystemLogResults
    {
        /// <summary>正常完成。</summary>
        public const string Success = "成功";

        /// <summary>操作有完成，但期間寫入過錯誤；可能是重試後成功，也可能少了部分資料。</summary>
        public const string SuccessWithErrors = "成功但有錯誤";

        /// <summary>檢查未通過，或錯誤已由程式處理並回覆訊息。</summary>
        public const string Failed = "失敗";

        /// <summary>發生未處理的例外。</summary>
        public const string Error = "錯誤";

        /// <summary>尚未登入或登入逾時。</summary>
        public const string NotSignedIn = "未登入";

        /// <summary>帳號沒有這項功能的權限。</summary>
        public const string NoPermission = "沒有權限";

        /// <summary>使用者在完成前離開頁面；離開前已經失敗的記為失敗。</summary>
        public const string Aborted = "使用者中斷";

        /// <summary>網站停止時還在執行，可能沒有完成。</summary>
        public const string Unfinished = "未完成";

        /// <summary>全部結果。</summary>
        public static readonly string[] All = { Success, SuccessWithErrors, Failed, Error, NotSignedIn, NoPermission, Aborted, Unfinished };
    }
}
