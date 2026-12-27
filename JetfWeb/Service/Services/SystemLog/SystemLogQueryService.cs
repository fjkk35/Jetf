using NLog;
using Service.Models.SystemLog;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

namespace Service.Services.SystemLog
{
    /// <summary>讀取系統紀錄並依條件篩選，只在主機上執行。</summary>
    public class SystemLogQueryService
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();
        private readonly SystemLogOptions _options;

        public SystemLogQueryService(SystemLogOptions options)
        {
            _options = options ?? throw new ArgumentNullException(nameof(options));
        }

        /// <summary>目前有紀錄的日期，由舊到新。</summary>
        public List<string> GetDates()
        {
            if (!Directory.Exists(_options.Directory)) return new List<string>();

            return Directory.GetDirectories(_options.Directory).Select(Path.GetFileName)
                .Where(name => File.Exists(GetPath(name)))
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToList();
        }

        /// <summary>讀取路徑與功能名稱的對照；選單檔讀不到時沒有名稱，仍可查詢紀錄。</summary>
        public SystemPageNames ReadPageNames()
        {
            try
            {
                return new SystemPageNames(string.IsNullOrEmpty(_options.MenuFile) ? Array.Empty<string>() : File.ReadAllLines(_options.MenuFile, Encoding.UTF8));
            }
            catch (IOException ex)
            {
                Logger.Error(ex, "讀取選單的功能名稱時發生錯誤");
                return new SystemPageNames(Array.Empty<string>());
            }
        }

        /// <summary>依時間先後讀取符合條件的紀錄。</summary>
        public IEnumerable<SystemLogEntry> Read(SystemLogFilter filter, CancellationToken cancellationToken)
        {
            var from = filter.From.ToString(SystemLogWriter.TimeFormat, CultureInfo.InvariantCulture);
            var to = filter.To.ToString(SystemLogWriter.TimeFormat, CultureInfo.InvariantCulture);
            var pages = string.IsNullOrEmpty(filter.Path) ? null : ReadPageNames();
            foreach (var date in GetDates().Where(name => string.CompareOrdinal(name, from.Substring(0, 10)) >= 0 && string.CompareOrdinal(name, to) < 0))
            {
                foreach (var line in ReadLines(GetPath(date)))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (!string.IsNullOrEmpty(filter.Keyword) && !line.Contains(filter.Keyword, StringComparison.OrdinalIgnoreCase)) continue;

                    var entry = SystemLogWriter.FromJson(line);
                    if (entry?.Time != null && string.CompareOrdinal(entry.Time, from) >= 0 && string.CompareOrdinal(entry.Time, to) < 0 && IsMatch(entry, filter, pages))
                        yield return entry;
                }
            }
        }

        private static bool IsMatch(SystemLogEntry entry, SystemLogFilter filter, SystemPageNames pages)
        {
            return IsSame(entry.Type, filter.Type)
                && (IsSame(entry.Level, filter.Level) || (IsSame("Error", filter.Level) && entry.Level == "Fatal"))
                && IsSame(entry.Result, filter.Result)
                && IsSame(entry.User, filter.User)
                && IsSame(entry.RequestId, filter.RequestId)
                && (pages == null || Contains(entry.Path, filter.Path) || Contains(pages.Find(entry.Path), filter.Path))
                && (filter.MinCostMs == null || entry.CostMs >= filter.MinCostMs);
        }

        private static bool Contains(string value, string expected) => value?.Contains(expected, StringComparison.OrdinalIgnoreCase) == true;

        private static bool IsSame(string value, string expected)
            => string.IsNullOrEmpty(expected) || string.Equals(value, expected, StringComparison.OrdinalIgnoreCase);

        /// <summary>以共用模式開啟，讀取期間網站仍可寫入。</summary>
        private static IEnumerable<string> ReadLines(string path)
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream, Encoding.UTF8);
            string line;
            while ((line = reader.ReadLine()) != null) yield return line;
        }

        private string GetPath(string date) => Path.Combine(_options.Directory, date, $"{date}_System.jsonl");
    }
}
