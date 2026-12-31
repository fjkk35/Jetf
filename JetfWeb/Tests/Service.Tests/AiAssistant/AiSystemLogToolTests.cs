using Anthropic.Helpers.Beta;
using Anthropic.Models.Beta.Messages;
using Service.Models.AiAssistant;
using Service.Models.SystemLog;
using Service.Services.AiAssistant;
using Service.Services.SystemLog;
using Service.Tests.Support;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace Service.Tests.AiAssistant
{
    /// <summary>AI 助手查詢系統紀錄：權限、個資與彙總。不呼叫 Claude API。</summary>
    public sealed class AiSystemLogToolTests : IDisposable
    {
        private readonly TemporaryDirectory _directory = new TemporaryDirectory();
        private readonly AiPersonalDataMasker _masker = new AiPersonalDataMasker();

        public AiSystemLogToolTests()
        {
            Directory.CreateDirectory(_directory.Combine("2026-12-27"));
            File.WriteAllLines(_directory.Combine("menu.js"), new[] { "id: 'search', title: '查詢', children: [", "{ id: 'SearchCargo', text: '貨況查詢V2', url: '~/SearchCargo/Index' }," });
            var lines = new[]
            {
                new SystemLogEntry
                {
                    Time = "2026-12-27 09:00:00.000", Level = "Info", Type = "request", User = "amy", Path = "/SearchCargo/Query", Result = "成功", CostMs = 900, RequestId = "r1",
                    Parameters = new JsonObject { ["CustCode"] = "CN00102", ["Recipient"] = "測試姓名", ["RecPhone"] = "0900000000" }
                },
                new SystemLogEntry { Time = "2026-12-27 10:00:00.000", Level = "Warn", Type = "request", User = "bob", Path = "/SearchCargo/Query", Result = "失敗", CostMs = 100, RequestId = "r2", Message = "逾時" },
                new SystemLogEntry { Time = "2026-12-27 10:00:00.000", Level = "Error", Type = "log", User = "bob", Path = "/SearchCargo/Query", RequestId = "r2", Message = "查詢時發生錯誤", ErrorType = "SqlException", Error = "Timeout", ErrorDetail = "外層說明", At = "SearchCargoService.Query", Line = 42, Target = "T1" }
            };
            File.WriteAllLines(Path.Combine(_directory.Root, "2026-12-27", "2026-12-27_System.jsonl"), lines.Select(SystemLogWriter.ToJson));
        }

        public void Dispose() => _directory.Dispose();

        [Fact]
        public void 沒有權限時不提供工具()
        {
            Assert.DoesNotContain(Create(false).Create(), tool => tool.Name == "search_system_log");
            Assert.Contains(Create(true).Create(), tool => tool.Name == "search_system_log");

            var access = new AiKnowledgeAccess(Array.Empty<AiKnowledgeDocument>(), Array.Empty<string>(), null);
            Assert.DoesNotContain("search_system_log", AiAssistantPrompt.Build(access, DateTime.Today));
            Assert.Contains("search_system_log", AiAssistantPrompt.Build(access, DateTime.Today, true));
            Assert.Contains("換成畫面上看到的欄位與選項名稱", AiAssistantPrompt.Build(access, DateTime.Today, true));
        }

        [Fact]
        public async Task 個資只顯示給使用者()
        {
            var tools = Create(true);

            var text = await Run(tools, new { from = "2026-12-27", to = "2026-12-27", keyword = "測試姓名" });

            Assert.Contains("符合 1 筆", text);
            Assert.Contains("CustCode=CN00102; Recipient=（有填寫，內容不提供）; RecPhone=（有填寫，內容不提供）", text);
            Assert.DoesNotContain("測試姓名", text);
            Assert.DoesNotContain("0900000000", text);
            Assert.Equal("CustCode=CN00102; Recipient=測試姓名; RecPhone=0900000000", Assert.Single(Assert.Single(tools.Tables).Rows)[4]);
        }

        /// <summary>使用者輸入的電話在 AI 端是代號，比對時換回原文。</summary>
        [Fact]
        public async Task 關鍵字的個資代號在主機上還原()
        {
            var token = _masker.Mask("0900000000");
            Assert.Contains("符合 1 筆", await Run(Create(true), new { from = "2026-12-27", to = "2026-12-27", keyword = token }));
        }

        [Fact]
        public async Task 明細由新到舊或依耗時排序()
        {
            var newest = await Run(Create(true), new { from = "2026-12-27", to = "2026-12-27", type = "request" });
            var slowest = await Run(Create(true), new { from = "2026-12-27", to = "2026-12-27", type = "request", slowest_first = true });

            Assert.True(newest.IndexOf("r2") < newest.IndexOf("r1"));
            Assert.True(slowest.IndexOf("r1") < slowest.IndexOf("r2"));
        }

        [Fact]
        public async Task 彙總錯誤與功能()
        {
            var errors = await Run(Create(true), new { from = "2026-12-27", to = "2026-12-27", group_by = "error" });
            var paths = await Run(Create(true), new { from = "2026-12-27", to = "2026-12-27", type = "request", group_by = "path" });

            Assert.Contains("Error：查詢時發生錯誤；SqlException：Timeout；外層說明（SearchCargoService.Query 第 42 行）\t1\t", errors);
            Assert.Contains("查詢 → 貨況查詢V2（/SearchCargo/Query）\t2\t1\t2\t500\t900\t2026-12-27 09:00:00.000\t2026-12-27 10:00:00.000", paths);
        }

        /// <summary>彙總不列處理對象，相同錯誤才會合併。</summary>
        [Fact]
        public async Task 明細列出處理對象()
        {
            var rows = await Run(Create(true), new { from = "2026-12-27", to = "2026-12-27", type = "log" });
            var groups = await Run(Create(true), new { from = "2026-12-27", to = "2026-12-27", group_by = "error" });

            Assert.Contains("第 42 行）；對象：T1", rows);
            Assert.DoesNotContain("T1", groups);
        }

        [Fact]
        public async Task 明細列出功能名稱且可用名稱查詢()
        {
            var text = await Run(Create(true), new { from = "2026-12-27", to = "2026-12-27", type = "request", path = "貨況查詢" });

            Assert.Contains("符合 2 筆", text);
            Assert.Contains("\tamy\t查詢 → 貨況查詢V2\t/SearchCargo/Query\t", text);
            Assert.Contains("沒有符合條件的紀錄", await Run(Create(true), new { from = "2026-12-27", to = "2026-12-27", path = "稅金查詢" }));
        }

        [Fact]
        public async Task 時間條件()
        {
            Assert.Contains("符合 1 筆", await Run(Create(true), new { from = "2026-12-27 09:00", to = "2026-12-27 10:00" }));
            Assert.Contains("沒有符合條件的紀錄", await Run(Create(true), new { from = "2026-12-26", to = "2026-12-26" }));
            await Assert.ThrowsAnyAsync<Exception>(() => Run(Create(true), new { from = "12/27" }));
            await Assert.ThrowsAnyAsync<Exception>(() => Run(Create(true), new { from = "2026-12-27", to = "2026-12-26" }));

            var today = Create(true).BuildLogFilter(Input(new { }), new DateTime(2026, 12, 27, 15, 0, 0));
            Assert.Equal((new DateTime(2026, 12, 27), new DateTime(2026, 12, 27, 15, 1, 0)), (today.From, today.To));
        }

        private AiAssistantTools Create(bool canReadLog) => new AiAssistantTools(
            new AiSchemaService(new Service.Data.JetfConnectionFactory("Server=none")),
            new AiSqlQueryService(new AiAssistantOptions()),
            new AiKnowledgeAccess(Array.Empty<AiKnowledgeDocument>(), Array.Empty<string>(), null),
            "tester",
            _masker,
            canReadLog ? new SystemLogQueryService(new SystemLogOptions { Directory = _directory.Root, MenuFile = _directory.Combine("menu.js") }) : null);

        private static async Task<string> Run(AiAssistantTools tools, object input)
        {
            var result = await ((BetaRunnableTool)tools.Create().Single(tool => tool.Name == "search_system_log")).Run(Input(input), CancellationToken.None);
            return result.Value as string ?? JsonSerializer.Serialize(result.Value);
        }

        private static BetaToolUseBlock Input(object input) => new BetaToolUseBlock
        {
            ID = "toolu_test",
            Name = "search_system_log",
            Input = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(JsonSerializer.Serialize(input))
        };
    }
}
