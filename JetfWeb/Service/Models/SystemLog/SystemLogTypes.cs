namespace Service.Models.SystemLog
{
    /// <summary>系統紀錄的種類。</summary>
    public static class SystemLogTypes
    {
        /// <summary>使用者的一次操作。</summary>
        public const string Request = "request";

        /// <summary>程式寫入的警告或錯誤。</summary>
        public const string Log = "log";

        /// <summary>登入與登出。</summary>
        public const string Login = "login";

        /// <summary>排程執行一次。</summary>
        public const string Job = "job";

        /// <summary>網站啟動與停止。</summary>
        public const string Site = "site";

        /// <summary>全部種類。</summary>
        public static readonly string[] All = { Request, Log, Login, Job, Site };
    }
}
