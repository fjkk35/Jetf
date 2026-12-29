namespace Service.Models.SystemLog
{
    /// <summary>系統紀錄的設定。</summary>
    public sealed class SystemLogOptions
    {
        /// <summary>所有 LOG 保留的天數，超過的日期資料夾在網站啟動時清除。</summary>
        public const int KeepDays = 30;

        /// <summary>紀錄檔的根目錄，底下依日期（yyyy-MM-dd）分資料夾；要和 NLog.config 的 systemLog 相同。</summary>
        public string Directory { get; set; }

        /// <summary>選單檔（Scripts/_Layout.js），用來把路徑換成功能名稱。</summary>
        public string MenuFile { get; set; }
    }
}
