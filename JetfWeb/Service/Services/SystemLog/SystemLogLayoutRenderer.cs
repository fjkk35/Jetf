using Microsoft.Data.SqlClient;
using NLog;
using NLog.LayoutRenderers;
using Service.Models.SystemLog;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace Service.Services.SystemLog
{
    /// <summary>NLog.config 的 ${system-log}：把一筆紀錄轉成一行 JSON，不含完整堆疊，完整內容仍在原本的紀錄檔。</summary>
    [LayoutRenderer("system-log")]
    public sealed class SystemLogLayoutRenderer : LayoutRenderer
    {
        private const int MaxMessageLength = 500;

        /// <summary>寫入一行 JSON。</summary>
        protected override void Append(StringBuilder builder, LogEventInfo logEvent)
        {
            builder.Append(SystemLogWriter.ToJson(Create(logEvent, SystemLogWriter.Current)));
        }

        /// <summary>組出一筆紀錄。</summary>
        internal static SystemLogEntry Create(LogEventInfo logEvent, SystemLogScope scope)
        {
            var entry = logEvent.Properties.TryGetValue(SystemLogWriter.EntryProperty, out var value) && value is SystemLogEntry existing
                ? existing
                : FromLog(logEvent);
            if (logEvent.Level >= LogLevel.Error) scope?.AddError();

            entry.Time = logEvent.TimeStamp.ToString(SystemLogWriter.TimeFormat, CultureInfo.InvariantCulture);
            entry.Level = logEvent.Level.Name;
            entry.RequestId = scope?.RequestId;
            entry.User ??= scope?.User;
            entry.Path ??= scope?.Path;
            entry.Job ??= scope?.Job;
            entry.Message = LogMasking.MaskText(entry.Message, MaxMessageLength);
            return entry;
        }

        private static SystemLogEntry FromLog(LogEventInfo logEvent)
        {
            var entry = new SystemLogEntry
            {
                Type = SystemLogTypes.Log,
                Source = logEvent.LoggerName?.Split('.').Last(),
                Message = logEvent.FormattedMessage,
                Target = logEvent.Properties.TryGetValue(SystemLogWriter.TargetProperty, out var target) ? LogMasking.MaskText(target?.ToString(), MaxMessageLength) : null
            };
            if (logEvent.Exception != null)
            {
                // 外層例外常只有「請參閱內部例外」，最內層才是真正原因。
                var cause = FindCause(logEvent.Exception);
                entry.ErrorType = cause.GetType().Name;
                entry.Error = LogMasking.MaskText(cause.Message, MaxMessageLength);
                entry.ErrorDetail = LogMasking.MaskText(DescribeOuter(logEvent.Exception, cause), MaxMessageLength);
                var frame = FindFrame(cause) ?? FindFrame(logEvent.Exception);
                if (frame != null)
                {
                    entry.At = Describe(frame.GetMethod());
                    entry.Line = frame.GetFileLineNumber() is var line && line > 0 ? line : null;
                }
            }

            return entry;
        }

        /// <summary>最內層的例外；資料庫與網路錯誤停在 SqlException、HttpRequestException，更內層只剩作業系統的簡短訊息。</summary>
        private static Exception FindCause(Exception exception)
        {
            while (exception.InnerException != null && !(exception.InnerException is Win32Exception)) exception = exception.InnerException;
            return exception;
        }

        /// <summary>
        /// 外層例外補充的說明，由外到內，最後加上 SQL 錯誤代碼。JSON 轉換失敗只取欄位位置，因為訊息可能帶有實際內容；
        /// 「請參閱內部例外」這類沒有資訊的訊息略過。
        /// </summary>
        private static string DescribeOuter(Exception exception, Exception cause)
        {
            var details = new List<string>();
            for (var current = exception; current != cause; current = current.InnerException)
            {
                var path = GetJsonPath(current);
                if (!string.IsNullOrEmpty(path)) details.Add($"JSON 欄位 {path}");
                else if (path == null && !IsWrapper(current)) details.Add(current.Message);
            }

            if (cause is SqlException sql) details.Add(DescribeSql(sql.Number, sql.Procedure, sql.LineNumber));

            return details.Count == 0 ? null : string.Join(" → ", details.Distinct());
        }

        /// <summary>SQL 錯誤代碼，例如 -2 為逾時、1205 為死結；在預存程序內發生時加上名稱與行號。</summary>
        internal static string DescribeSql(int number, string procedure, int line)
            => string.IsNullOrEmpty(procedure) ? $"SQL 錯誤 {number}" : $"SQL 錯誤 {number}，{procedure} 第 {line} 行";

        /// <summary>JSON 轉換失敗的欄位位置；不是 JSON 例外時為 null，沒有位置時為空字串。</summary>
        private static string GetJsonPath(Exception exception) => exception switch
        {
            Newtonsoft.Json.JsonSerializationException error => error.Path ?? string.Empty,
            Newtonsoft.Json.JsonReaderException error => error.Path ?? string.Empty,
            System.Text.Json.JsonException error => error.Path ?? string.Empty,
            _ => null
        };

        private static bool IsWrapper(Exception exception)
            => exception is AggregateException || exception is TargetInvocationException
                || exception.Message.Contains("inner exception", StringComparison.OrdinalIgnoreCase) || exception.Message.Contains("內部例外", StringComparison.Ordinal);

        /// <summary>找出最接近錯誤發生處的自家程式。</summary>
        private static StackFrame FindFrame(Exception exception)
            => new StackTrace(exception, true).GetFrames().FirstOrDefault(frame => IsOwnCode(frame.GetMethod()?.DeclaringType));

        private static bool IsOwnCode(Type type)
        {
            var name = type?.Assembly.GetName().Name;
            return name != null && (name.StartsWith("Service", StringComparison.Ordinal) || name.StartsWith("JETFTAX", StringComparison.Ordinal) || name == "JetfCommon" || name.StartsWith("JetfData", StringComparison.Ordinal) || name == "TelegramLibrary" || name == "CompanyRegistrationLibrary");
        }

        /// <summary>「類別.方法」。非同步方法與 Lambda 編譯後的名稱類似 &lt;Upload&gt;d__5，還原成原本的方法名稱。</summary>
        private static string Describe(MethodBase method)
        {
            var type = method.DeclaringType;
            var name = method.Name;
            while (type.DeclaringType != null && type.Name.StartsWith('<'))
            {
                if (type.Name[1] != '>') name = type.Name;
                type = type.DeclaringType;
            }

            var original = Regex.Match(name, "^<([^>]+)>");
            return $"{type.Name}.{(original.Success ? original.Groups[1].Value : name)}";
        }
    }
}
