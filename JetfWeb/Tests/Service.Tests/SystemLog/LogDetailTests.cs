using NLog;
using Service.Extensions;
using Service.Models.SystemLog;
using Service.Services.CptTradeVan;
using Service.Services.SystemLog;
using Service.Services.WorkLoad;
using Service.Tests.Support;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace Service.Tests.SystemLog
{
    /// <summary>紀錄要能看出是哪一筆資料、哪個預存程序，以及網站停止時沒有做完的項目。</summary>
    [Collection(CapturedLog.Collection)]
    public sealed class LogDetailTests
    {
        private static readonly Logger Logger = LogManager.GetLogger("LogDetail");

        [Fact]
        public void 逐筆處理的錯誤記錄處理對象()
        {
            using var log = new CapturedLog();
            var target = $"T{Guid.NewGuid():N}";

            Logger.For(target).Error(new InvalidOperationException("逾時"), "查詢主號時發生錯誤");
            Logger.For(null).Error($"沒有對象 {target}");

            var entries = log.Find(target);
            Assert.Equal(("查詢主號時發生錯誤", target, "逾時"), (entries[0].Message, entries[0].Target, entries[0].Error));
            Assert.Null(entries[1].Target);
        }

        [Fact]
        public async Task 關貿錯誤記錄單號與第幾次查詢且不含個資()
        {
            using var log = new CapturedLog();
            var number = $"H{Guid.NewGuid():N}";
            var portal = new StubHttpClientFactory("{\"status\":\"ok\",\"msg\":\"查詢成功\"}") { FailCount = 1 };

            var result = await new CptPortalApi(portal).GetGb321Async(new Dictionary<string, string>
            {
                ["tab1.hawb"] = number,
                ["tab1.mawb"] = "",
                ["idNo"] = "測試證號"
            });

            Assert.Equal(("ok", 2), (result.Status, portal.RequestCount));
            var entry = Assert.Single(log.Find(number));
            Assert.Equal(("Error", $"tab1.hawb={number}，第 1 次查詢"), (entry.Level, entry.Target));
            Assert.Contains("GB321 | HTTP 500", entry.Message);
        }

        [Fact]
        public void 關貿查詢對象只列出單號()
        {
            Assert.Equal("mawb=M1，declno=D1", CptPortalApi.DescribeTarget(new Dictionary<string, string>
            {
                ["mawb"] = "M1",
                ["declno"] = "D1",
                ["idNo"] = "A100000000",
                ["userId"] = "tester"
            }));
            Assert.Equal(string.Empty, CptPortalApi.DescribeTarget(new Dictionary<string, string>()));
        }

        [Theory]
        [InlineData(false, "找不到表頭「主號、分號、艙單號碼、船班」")]
        [InlineData(true, "有表頭，但沒有四個欄位都有值的資料列")]
        public void 艙單檔案沒有資料時記錄原因(bool hasHeader, string reason)
        {
            using var log = new CapturedLog();
            using var directory = new TemporaryDirectory();
            var sheet = $"{Guid.NewGuid():N}".Substring(0, 20);
            var header = hasHeader ? new object[] { "主號", "分號", "艙單號碼", "船班" } : new object[] { "主提單", "分提單", "艙單", "船名" };
            using (var workbook = Workbooks.Xlsx(sheet, header, new object[] { "M1", "B1", "", "V1" }))
                File.WriteAllBytes(directory.Combine("manifest.xlsx"), workbook.ToArray());

            var table = (System.Data.DataTable)Target.Call<WorkLoadService>("ReadExcelSeaManifest", directory.Combine("manifest.xlsx"));

            Assert.Empty(table.Rows);
            var entry = Assert.Single(log.Find(sheet));
            Assert.Equal("Warn", entry.Level);
            Assert.EndsWith(reason, entry.Message);
        }

        [Fact]
        public void 網站停止時記錄仍在執行的項目()
        {
            using var log = new CapturedLog();
            var marker = $"{Guid.NewGuid():N}";
            var running = new SystemLogScope { User = "amy", Path = $"/Running/{marker}" };
            var finished = new SystemLogScope { User = "amy", Path = $"/Finished/{marker}" };
            var broken = new SystemLogScope { Job = $"Broken-{marker}" };
            var parameters = new Dictionary<string, object> { ["fileName"] = "a.xlsx" };
            RunningOperations.Add(null, () => new SystemLogEntry());
            RunningOperations.Add(broken, () => throw new InvalidOperationException("無法讀取"));
            RunningOperations.Add(running, () => new SystemLogEntry { Type = SystemLogTypes.Request, Method = "POST", Parameters = SystemLogParameters.Build(parameters) });
            RunningOperations.Add(finished, () => new SystemLogEntry { Type = SystemLogTypes.Request });
            RunningOperations.Remove(finished);
            try
            {
                RunningOperations.WriteUnfinished();
            }
            finally
            {
                RunningOperations.Remove(running);
                RunningOperations.Remove(broken);
            }

            var entries = log.Find(marker);
            Assert.Equal(2, entries.Count);
            var entry = Assert.Single(entries, item => item.Type == "request");
            Assert.Equal(("未完成", "Warn", "網站停止時仍在執行"), (entry.Result, entry.Level, entry.Message));
            Assert.Equal((running.RequestId, "amy", running.Path, "POST"), (entry.RequestId, entry.User, entry.Path, entry.Method));
            Assert.Equal("a.xlsx", (string)entry.Parameters["fileName"]);
            Assert.NotNull(entry.CostMs);
            Assert.Equal(("無法讀取", broken.Job), entries.Where(item => item.Type == "log").Select(item => (item.Error, item.Job)).Single());
        }
    }
}
