using NLog;
using Service.Services.SystemLog;

namespace Service.Extensions
{
    /// <summary>
    /// 寫入紀錄檔的共用方法。
    /// </summary>
    public static class LoggerExtensions
    {
        /// <summary>
        /// 標示正在處理的對象。逐筆處理時使用，訊息維持固定文字，相同錯誤才能彙總。
        /// </summary>
        /// <param name="logger">原本的 Logger。</param>
        /// <param name="target">單號、檔名等可以找到該筆資料的內容，不可放姓名、電話、地址或身分證號。</param>
        /// <returns>帶有處理對象的 Logger。</returns>
        public static Logger For(this Logger logger, string target) => logger.WithProperty(SystemLogWriter.TargetProperty, target);
    }
}
