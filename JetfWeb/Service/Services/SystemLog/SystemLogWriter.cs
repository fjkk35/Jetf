using NLog;
using Service.Models.SystemLog;
using System;
using System.Collections.Generic;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Service.Services.SystemLog
{
    /// <summary>
    /// 寫入給 AI 助手查詢的系統紀錄。錯誤不需要呼叫這裡，照常使用 Logger.Error(ex, "說明")，
    /// NLog.config 會同時寫到原本的紀錄檔與系統紀錄。
    /// </summary>
    public static class SystemLogWriter
    {
        /// <summary>操作、登入、排程紀錄使用的 NLog logger 名稱。</summary>
        public const string LoggerName = "SystemLog";

        internal const string EntryProperty = "systemLogEntry";

        /// <summary>處理對象的屬性名稱，NLog.config 也使用這個名稱。</summary>
        internal const string TargetProperty = "target";

        internal const string TimeFormat = "yyyy-MM-dd HH:mm:ss.fff";
        private const string ScopeProperty = "systemLogScope";

        /// <summary>執行中的排程名稱，NLog.config 用來把排程錯誤寫到獨立的檔案。</summary>
        private const string JobProperty = "jobName";

        private static readonly Logger Logger = LogManager.GetLogger(LoggerName);

        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            // 中文直接寫出，方便用文字編輯器查看。
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        /// <summary>目前的操作或排程；不在操作期間時為 null。</summary>
        public static SystemLogScope Current => ScopeContext.TryGetProperty(ScopeProperty, out var scope) ? scope as SystemLogScope : null;

        /// <summary>開始一次操作或排程，釋放回傳值時結束。</summary>
        public static IDisposable Begin(SystemLogScope scope) => ScopeContext.PushProperties(new[]
        {
            new KeyValuePair<string, object>(ScopeProperty, scope),
            new KeyValuePair<string, object>(JobProperty, scope.Job)
        });

        /// <summary>寫入一筆紀錄，帶上目前操作的編號、帳號與路徑。</summary>
        public static void Write(SystemLogEntry entry)
        {
            var level = entry.Result == null || entry.Result == SystemLogResults.Success || entry.Result == SystemLogResults.NotSignedIn || entry.Result == SystemLogResults.Aborted
                ? LogLevel.Info
                : LogLevel.Warn;
            var log = LogEventInfo.Create(level, LoggerName, entry.Message);
            log.Properties[EntryProperty] = entry;
            Logger.Log(log);
        }

        /// <summary>寫入登入或登出；reason 有值表示失敗。</summary>
        public static void WriteLogin(string userId, string method, string ip, string reason = null)
        {
            Write(new SystemLogEntry
            {
                Type = SystemLogTypes.Login,
                User = LogMasking.MaskText(userId, 50),
                Method = method,
                Ip = ip,
                Result = reason == null ? SystemLogResults.Success : SystemLogResults.Failed,
                Message = reason
            });
        }

        /// <summary>轉成一行 JSON。</summary>
        internal static string ToJson(SystemLogEntry entry) => JsonSerializer.Serialize(entry, JsonOptions);

        /// <summary>讀回一行 JSON；網站正在寫入的最後一行可能不完整，此時為 null。</summary>
        internal static SystemLogEntry FromJson(string line)
        {
            try
            {
                return JsonSerializer.Deserialize<SystemLogEntry>(line);
            }
            catch (JsonException)
            {
                return null;
            }
        }
    }
}
