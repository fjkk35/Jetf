using Anthropic.Helpers.Beta;
using Anthropic.Models.Beta.Messages;
using Service.Models.AiAssistant;
using Service.Models.SystemLog;
using Service.Services.SystemLog;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Service.Services.AiAssistant
{
    /// <summary>查詢系統紀錄的工具，只提供給有「AI 助手查詢系統紀錄」權限的帳號。</summary>
    public sealed partial class AiAssistantTools
    {
        private const string SystemLogToolName = "search_system_log";
        private const int MaxLogRows = 50;
        private const int MaxLogGroups = 30;

        private static readonly string[] LogGroups = { "error", "path", "user", "job", "result", "hour" };

        private IBetaRunnableTool CreateSystemLogTool()
        {
            JsonElement Text(string description) => JsonSerializer.SerializeToElement(new { type = "string", description });
            JsonElement Choice(string[] values, string description) => JsonSerializer.SerializeToElement(new { type = "string", @enum = values, description });

            return CreateTool(
                SystemLogToolName,
                $"查詢網站的系統紀錄（約保留 {SystemLogOptions.KeepDays} 天）：使用者操作、登入登出、排程執行、警告與錯誤。統計或找原因時先用 group_by 彙總，再用條件查明細；明細最多 {MaxLogRows} 筆，由新到舊。" +
                "種類 type：request＝使用者操作（帳號、功能、路徑、耗時、結果、畫面送出的條件）、log＝程式記錄的警告或錯誤、login＝登入登出、job＝排程、site＝網站啟動停止。" +
                "同一次操作的 request 與 log 有相同編號，用 request_id 可找出錯誤是哪次操作造成。查錯誤用 type=log、level=Error。",
                new Dictionary<string, JsonElement>
                {
                    ["from"] = Text("開始時間（含），yyyy-MM-dd 或 yyyy-MM-dd HH:mm；省略為今天 00:00"),
                    ["to"] = Text("結束時間，格式同上；只有日期時包含當天整天，省略為現在"),
                    ["type"] = Choice(SystemLogTypes.All, "種類"),
                    ["level"] = Choice(new[] { "Info", "Warn", "Error" }, "等級"),
                    ["result"] = Choice(SystemLogResults.All, $"操作、登入或排程的結果；「{SystemLogResults.SuccessWithErrors}」表示有完成但期間寫入過錯誤，可能是重試後成功，也可能少了部分資料，要用 request_id 查錯誤；「{SystemLogResults.Unfinished}」表示網站停止時還在執行"),
                    ["user"] = Text("登入帳號，需完全相同"),
                    ["path"] = Text("功能名稱或網址路徑的一部分，例如 海快錯單作業 或 SeaTaxUpload"),
                    ["keyword"] = Text("任何欄位包含的文字，例如單號、客戶代號、排程名稱或錯誤訊息"),
                    ["request_id"] = Text("操作編號"),
                    ["min_cost_ms"] = JsonSerializer.SerializeToElement(new { type = "integer", description = "耗時至少幾毫秒" }),
                    ["group_by"] = Choice(LogGroups, "彙總方式：error＝相同錯誤、path＝功能路徑、user＝帳號、job＝排程、result＝結果、hour＝小時；省略則列出明細"),
                    ["slowest_first"] = JsonSerializer.SerializeToElement(new { type = "boolean", description = "明細改成耗時由長到短" })
                },
                Array.Empty<string>(),
                SearchSystemLogAsync);
        }

        private Task<string> SearchSystemLogAsync(BetaToolUseBlock toolUse, CancellationToken cancellationToken)
        {
            var filter = BuildLogFilter(toolUse, DateTime.Now);
            var entries = _systemLog.Read(filter, cancellationToken);
            var pages = _systemLog.ReadPageNames();
            var groupBy = GetString(toolUse, "group_by");
            var text = string.IsNullOrEmpty(groupBy)
                ? DescribeLogRows(entries, pages, toolUse.Input.TryGetValue("slowest_first", out var slowest) && slowest.ValueKind == JsonValueKind.True)
                : DescribeLogGroups(entries, pages, groupBy);
            var dates = _systemLog.GetDates();
            var range = dates.Count == 0 ? "目前沒有任何紀錄檔" : $"有紀錄的日期：{dates[0]}～{dates[^1]}";

            // 錯誤訊息可能夾帶電話或身分證字號，送出前再遮罩一次。
            return Task.FromResult(_masker.Mask($"查詢期間：{filter.From:yyyy-MM-dd HH:mm}～{filter.To:yyyy-MM-dd HH:mm}（{range}）\n{text}"));
        }

        /// <summary>把工具參數轉成查詢條件；關鍵字中的個資代號換回實際值，只在主機上比對。</summary>
        internal SystemLogFilter BuildLogFilter(BetaToolUseBlock toolUse, DateTime now)
        {
            var from = ParseLogTime(GetString(toolUse, "from"), out _) ?? now.Date;
            var to = ParseLogTime(GetString(toolUse, "to"), out var isDateOnly) ?? now.AddMinutes(1);
            if (isDateOnly) to = to.AddDays(1);
            if (to <= from) throw new BetaToolError("結束時間要晚於開始時間");

            return new SystemLogFilter
            {
                From = from,
                To = to,
                Type = GetString(toolUse, "type"),
                Level = GetString(toolUse, "level"),
                Result = GetString(toolUse, "result"),
                User = GetString(toolUse, "user"),
                Path = GetString(toolUse, "path"),
                Keyword = _masker.Unmask(GetString(toolUse, "keyword")),
                RequestId = GetString(toolUse, "request_id"),
                MinCostMs = toolUse.Input.TryGetValue("min_cost_ms", out var cost) && cost.ValueKind == JsonValueKind.Number ? (long?)cost.GetDouble() : null
            };
        }

        private static DateTime? ParseLogTime(string text, out bool isDateOnly)
        {
            isDateOnly = false;
            if (string.IsNullOrEmpty(text)) return null;
            if (DateTime.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            {
                isDateOnly = true;
                return date;
            }

            return DateTime.TryParseExact(text, new[] { "yyyy-MM-dd HH:mm", "yyyy-MM-dd HH:mm:ss" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out var time)
                ? time
                : throw new BetaToolError($"時間「{text}」格式錯誤，請用 yyyy-MM-dd 或 yyyy-MM-dd HH:mm");
        }

        private string DescribeLogRows(IEnumerable<SystemLogEntry> entries, SystemPageNames pages, bool slowestFirst)
        {
            // 只保留要顯示的筆數，避免把整段期間的紀錄都放在記憶體。
            var kept = new PriorityQueue<SystemLogEntry, (long Cost, string Time)>();
            var total = 0;
            foreach (var entry in entries)
            {
                total++;
                kept.Enqueue(entry, (slowestFirst ? entry.CostMs ?? -1 : 0, entry.Time));
                if (kept.Count > MaxLogRows) kept.Dequeue();
            }

            if (total == 0) return "沒有符合條件的紀錄。";

            var rows = new List<SystemLogEntry>();
            while (kept.TryDequeue(out var entry, out _)) rows.Add(entry);
            rows.Reverse();

            var builder = new StringBuilder();
            builder.AppendLine(total > rows.Count ? $"符合 {total} 筆，只列出 {rows.Count} 筆：" : $"符合 {total} 筆：");
            builder.AppendLine("時間\t種類\t等級\t帳號\t功能\t路徑或排程\t結果\t毫秒\t說明\t條件\t編號");
            var fullRows = new List<string[]>();
            var lookups = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var row in rows)
            {
                var parameters = SystemLogParameters.DescribeForAi(row.Parameters, row.Path, out var hidden);
                lookups.UnionWith(SystemLogParameters.FindLookups(row.Parameters, row.Path));
                if (hidden) fullRows.Add(new[] { row.Time, row.User, pages.Find(row.Path), row.Path, SystemLogParameters.Describe(row.Parameters, row.Path) });
                builder.AppendLine(string.Join("\t", new[]
                {
                    row.Time, row.Type, row.Level, row.User, pages.Find(row.Path), row.Job ?? row.Path, row.Result, row.CostMs?.ToString(CultureInfo.InvariantCulture), DescribeLogRow(row), parameters, row.RequestId
                }.Select(OneLine)));
            }

            if (lookups.Count > 0) builder.AppendLine($"條件中的代號，回答會用到時先用 run_select_query 查出名稱：{string.Join("；", lookups)}。");

            if (fullRows.Count > 0)
            {
                lock (_callsLock)
                {
                    _tables.Add(new AiResultTable { Columns = new List<string> { "時間", "帳號", "功能", "路徑", "查詢或送出的條件" }, Rows = fullRows });
                }

                builder.AppendLine($"標示「{SystemLogParameters.HiddenText}」的條件是個資，完整內容已直接以表格顯示給使用者，不要猜測。");
            }

            return builder.ToString();
        }

        private static string DescribeLogGroups(IEnumerable<SystemLogEntry> entries, SystemPageNames pages, string groupBy)
        {
            Func<SystemLogEntry, string> key = groupBy switch
            {
                "error" => entry => entry.Type == SystemLogTypes.Log ? $"{entry.Level}：{DescribeLogMessage(entry)}" : null,
                "path" => entry => pages.Find(entry.Path) is string name ? $"{name}（{entry.Path}）" : entry.Path,
                "user" => entry => entry.User ?? "（沒有帳號）",
                "job" => entry => entry.Job,
                "result" => entry => entry.Result,
                "hour" => entry => entry.Time.Substring(0, 13),
                _ => throw new BetaToolError($"group_by 只能是 {string.Join("、", LogGroups)}")
            };

            var groups = new Dictionary<string, LogSummary>(StringComparer.Ordinal);
            foreach (var entry in entries)
            {
                var name = key(entry);
                if (string.IsNullOrEmpty(name)) continue;
                if (!groups.TryGetValue(name, out var summary)) summary = groups[name] = new LogSummary();
                summary.Add(entry);
            }

            if (groups.Count == 0) return "沒有符合條件的紀錄。";

            var ordered = groupBy == "hour" ? groups.OrderBy(item => item.Key, StringComparer.Ordinal) : groups.OrderByDescending(item => item.Value.Count).ThenBy(item => item.Key, StringComparer.Ordinal);
            var builder = new StringBuilder();
            builder.AppendLine(groups.Count > MaxLogGroups ? $"共 {groups.Count} 組，只列出 {MaxLogGroups} 組：" : $"共 {groups.Count} 組：");
            builder.AppendLine("項目\t筆數\t未成功\t帳號數\t平均毫秒\t最長毫秒\t第一次\t最後一次");
            foreach (var (name, summary) in ordered.Take(MaxLogGroups))
            {
                builder.AppendLine($"{OneLine(name)}\t{summary.Count}\t{summary.Unsuccessful}\t{summary.Users.Count}\t{summary.AverageCost}\t{summary.MaxCost}\t{summary.First}\t{summary.Last}");
            }

            return builder.ToString();
        }

        /// <summary>明細多列出處理對象；彙總相同錯誤時不列，否則每個單號會各成一組。</summary>
        private static string DescribeLogRow(SystemLogEntry entry)
            => entry.Target == null ? DescribeLogMessage(entry) : $"{DescribeLogMessage(entry)}；對象：{entry.Target}";

        private static string DescribeLogMessage(SystemLogEntry entry)
        {
            var error = entry.ErrorType == null ? null : $"{entry.ErrorType}：{entry.Error}{(entry.ErrorDetail == null ? null : $"；{entry.ErrorDetail}")}{(entry.At == null ? null : $"（{entry.At}{(entry.Line == null ? null : $" 第 {entry.Line} 行")}）")}";
            var login = entry.Type == SystemLogTypes.Login ? string.Join(" ", new[] { entry.Method, entry.Ip }.Where(text => !string.IsNullOrEmpty(text))) : null;
            return string.Join("；", new[] { login, entry.Message, error }.Where(text => !string.IsNullOrEmpty(text)));
        }

        private static string OneLine(string text) => text?.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ');

        /// <summary>一組紀錄的統計。</summary>
        private sealed class LogSummary
        {
            private long _totalCost;
            private int _costCount;

            public int Count { get; private set; }

            public int Unsuccessful { get; private set; }

            public HashSet<string> Users { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            public long? AverageCost => _costCount == 0 ? null : _totalCost / _costCount;

            public long? MaxCost { get; private set; }

            public string First { get; private set; }

            public string Last { get; private set; }

            public void Add(SystemLogEntry entry)
            {
                Count++;
                if (entry.Result != null && entry.Result != SystemLogResults.Success) Unsuccessful++;
                if (entry.User != null) Users.Add(entry.User);
                First ??= entry.Time;
                Last = entry.Time;
                if (entry.CostMs == null) return;

                _totalCost += entry.CostMs.Value;
                _costCount++;
                MaxCost = Math.Max(MaxCost ?? 0, entry.CostMs.Value);
            }
        }
    }
}
