using Hangfire;
using Hangfire.Common;
using Hangfire.Server;
using Hangfire.Storage;
using JETFTAX.Infrastructure;
using JETFTAX.Tests.Support;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;
using NLog;
using NLog.Config;
using NLog.Targets;
using Service.Extensions;
using Service.Models;
using Service.Models.AiAssistant;
using Service.Models.SystemLog;
using Service.Services.SystemLog;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace JETFTAX.Tests
{
    /// <summary>會切換或讀取 NLog 設定的測試，不可同時執行。</summary>
    [CollectionDefinition("NLog")]
    public sealed class NLogCollection
    {
    }

    /// <summary>密碼與簽章不寫入紀錄檔，以及操作、登入與排程的系統紀錄。</summary>
    [Collection("NLog")]
    public sealed class RequestLogTests
    {
        private const string Secret = "S3cret-value";

        /// <summary>以網站實際的 NLog.config 執行，再從紀錄檔讀回。</summary>
        [Fact]
        public async Task 登入與操作寫入系統紀錄且不含密碼與簽章()
        {
            using var browser = TestSite.Browser();
            var user = $"sso{Guid.NewGuid():N}".Substring(0, 12);
            var start = DateTime.Now.AddSeconds(-1);

            await browser.GetAsync($"/login/sso?userId={user}&timestamp=abc&sign={Secret}");
            await browser.PostAsync("/Account/Login", new StringContent($"{{\"account\":\"{user}\",\"password\":\"{Secret}\",\"code\":\"{Secret}\"}}", Encoding.UTF8, "application/json"));
            await browser.GetAsync($"/SearchCargo/Index?mark={user}");
            using var signedIn = await TestSite.SignedInBrowser("SearchTax");
            await signedIn.GetAsync("/SearchCargo/Index");
            await browser.GetAsync($"/no-such-page/{user}");
            LogManager.Flush();

            var entries = Read(start);
            var login = Assert.Single(entries, entry => entry.Type == "login" && entry.User == user && entry.Method == "SSO");
            Assert.Equal(("失敗", "Timestamp 格式錯誤", "Warn"), (login.Result, login.Message, login.Level));
            Assert.NotNull(login.Ip);
            var sso = Assert.Single(entries, entry => entry.Type == "request" && entry.RequestId == login.RequestId);
            Assert.Equal((400, "失敗", "***"), (sso.Status, sso.Result, (string)sso.Parameters["sign"]));

            var post = Assert.Single(entries, entry => entry.Type == "request" && entry.Path == "/Account/Login" && entry.Method == "POST" && (string)entry.Parameters["vm"]["account"] == user);
            Assert.Equal(("***", "***"), ((string)post.Parameters["vm"]["password"], (string)post.Parameters["vm"]["code"]));

            Assert.Contains(entries, entry => entry.Path == "/SearchCargo/Index" && entry.Result == "未登入" && entry.User == null);
            Assert.Contains(entries, entry => entry.Path == "/SearchCargo/Index" && entry.Result == "沒有權限" && entry.User == "tester");
            Assert.Contains(entries, entry => entry.Path == $"/no-such-page/{user}" && entry.Status == 404 && entry.Result == "失敗");
            Assert.DoesNotContain(entries, entry => entry.Path == "/test/sign-in");

            // 原本的文字紀錄檔也不可出現。
            foreach (var file in Directory.GetFiles(Path.Combine(Program.LogDirectory, $"{DateTime.Now:yyyy-MM-dd}"), "*", SearchOption.AllDirectories))
            {
                using var reader = new StreamReader(new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite));
                Assert.DoesNotContain(Secret, await reader.ReadToEndAsync());
            }
        }

        [Fact]
        public void 標示LogMask的參數與欄位不記錄()
        {
            var method = typeof(Controllers.AiAssistantController).GetMethod("Chat");
            var http = FakeHttp.Create("/AiAssistant/Chat", "POST");
            var context = EmptyController.Context(http);
            context.ActionDescriptor.Parameters = method.GetParameters().Select(parameter => (Microsoft.AspNetCore.Mvc.Abstractions.ParameterDescriptor)new ControllerParameterDescriptor { Name = parameter.Name, ParameterInfo = parameter }).ToList();

            new RequestTraceFilter().OnActionExecuting(new ActionExecutingContext(context, new List<IFilterMetadata>(), new Dictionary<string, object>
            {
                ["messages"] = new List<AiChatMessage> { new AiChatMessage { Role = "user", Content = "問題" } }
            }, null));

            Assert.Equal("***", RequestLogContext.GetParameters(http)["messages"]);
        }

        /// <summary>執行中停止網站時，留下和一般紀錄相同編號與參數；結束後不再出現。</summary>
        [Fact]
        public async Task 網站停止時記錄執行中的操作()
        {
            var previous = LogManager.Configuration;
            var target = new MemoryTarget { Layout = new NLog.Layouts.SimpleLayout("${system-log}") };
            var configuration = new LoggingConfiguration();
            configuration.AddRule(LogLevel.Info, LogLevel.Fatal, target);
            LogManager.Configuration = configuration;
            try
            {
                var path = $"/Demo/{Guid.NewGuid():N}";
                var http = FakeHttp.Create(path, "POST");
                http.SetEndpoint(new Endpoint(null, new EndpointMetadataCollection(new ControllerActionDescriptor()), "Demo"));

                await new RequestLogMiddleware(context =>
                {
                    var action = EmptyController.Context(context);
                    action.ActionDescriptor.Parameters = new List<Microsoft.AspNetCore.Mvc.Abstractions.ParameterDescriptor>();
                    new RequestTraceFilter().OnActionExecuting(new ActionExecutingContext(action, new List<IFilterMetadata>(), new Dictionary<string, object> { ["mainNumber"] = "M1" }, null));
                    RunningOperations.WriteUnfinished();
                    return Task.CompletedTask;
                }).InvokeAsync(http);
                RunningOperations.WriteUnfinished();

                var entries = target.Logs.Select(line => System.Text.Json.JsonSerializer.Deserialize<SystemLogEntry>(line)).Where(entry => entry.Path == path).ToList();
                Assert.Equal(new[] { "未完成", "成功" }, entries.Select(entry => entry.Result));
                Assert.Equal(("request", "POST", "M1"), (entries[0].Type, entries[0].Method, (string)entries[0].Parameters["mainNumber"]));
                Assert.Equal(entries[1].RequestId, entries[0].RequestId);
            }
            finally
            {
                LogManager.Configuration = previous;
            }
        }

        public static TheoryData<object, string> Failures => new TheoryData<object, string>
        {
            { new ResponseModel("檔案格式錯誤"), "檔案格式錯誤" },
            { new ResponseModel { status = Status.error, msg = "查無資料" }, "查無資料" },
            { new { success = false, error = "逾時" }, "逾時" },
            { new { Success = false, Message = "失敗" }, "失敗" },
            { new { IsSuccess = false }, "" },
            { new { error = "上傳失敗" }, "上傳失敗" },
            { new { fileGuid = "", fileName = "", msg = "匯出失敗" }, "匯出失敗" },
            { Upload(new { data = new[] { new { RowNo = 2, FailReason = "單號：必填" }, new { RowNo = 5, FailReason = "單號：必填" }, new { RowNo = 3, FailReason = "金額：格式錯誤" } } }), "上傳失敗　原因：單號：必填，2 筆（第 2、5 列）；金額：格式錯誤，1 筆（第 3 列）" },
            { Upload(new { Errors = new[] { new { RowNo = 4, FieldName = "單號", Reason = "不可為空" } } }), "上傳失敗　原因：單號：不可為空，1 筆（第 4 列）" },
            { Upload(Enumerable.Range(1, 7).Select(row => new { RowNo = row, Reason = "重複" }).ToList()), "上傳失敗　原因：重複，7 筆（第 1、2、3、4、5 列…）" },
            { Upload(new List<string> { "A", "B", "C", "D" }), "上傳失敗　原因：A，1 筆；B，1 筆；C，1 筆；另有 1 種原因" },
            { Upload(new { data = new[] { new { TrackingNo = "T1", Reason = (string)null } } }), "上傳失敗" },
            { Upload("新密碼"), "上傳失敗" },
            { new ResponseModel(), null },
            { new { status = Status.success, error = "" }, null },
            { new { fileGuid = "1", msg = "完成" }, null },
            { new { error = "" }, null },
            { new List<string> { "A" }, null },
            { "文字", null }
        };

        private static ResponseModel Upload(object details) => new ResponseModel
        {
            status = Status.error,
            msg = "上傳失敗",
            ReturnObject = details
        };

        [Theory]
        [MemberData(nameof(Failures))]
        public void 從回應內容判斷操作失敗(object value, string expected) => Assert.Equal(expected, RequestLogContext.FindFailure(new JsonResult(value)));

        [Fact]
        public void 其他回應不視為失敗()
        {
            Assert.Null(RequestLogContext.FindFailure(null));
            Assert.Null(RequestLogContext.FindFailure(new JsonResult(null)));
            Assert.Null(RequestLogContext.FindFailure(new ViewResult()));
        }

        /// <summary>
        /// errors 為期間寫入的錯誤筆數；failure 為回覆給使用者的失敗訊息，null 表示回覆成功；aborted 表示寫出回應前使用者已離開。
        /// </summary>
        [Theory]
        [InlineData(0, null, false, "成功", null, "Info")]
        [InlineData(2, null, false, "成功但有錯誤", "執行期間有 2 筆錯誤", "Warn")]
        [InlineData(1, "逾時", false, "失敗", "逾時", "Warn")]
        [InlineData(1, "", false, "失敗", "執行期間有 1 筆錯誤", "Warn")]
        [InlineData(0, null, true, "使用者中斷", null, "Info")]
        [InlineData(3, null, true, "使用者中斷", "執行期間有 3 筆錯誤", "Info")]
        [InlineData(1, "逾時", true, "失敗", "逾時（使用者已離開頁面）", "Warn")]
        public async Task 操作結果包含期間的錯誤與中斷前的失敗(int errors, string failure, bool aborted, string result, string message, string level)
        {
            var previous = LogManager.Configuration;
            var target = new MemoryTarget { Layout = new NLog.Layouts.SimpleLayout("${system-log}") };
            var configuration = new LoggingConfiguration();
            configuration.AddRule(LogLevel.Info, LogLevel.Fatal, target);
            LogManager.Configuration = configuration;
            try
            {
                var path = $"/Demo/{Guid.NewGuid():N}";
                var http = FakeHttp.Create(path, "POST");
                http.SetEndpoint(new Endpoint(null, new EndpointMetadataCollection(new ControllerActionDescriptor()), "Demo"));
                if (aborted) http.RequestAborted = new CancellationToken(true);

                await new RequestLogMiddleware(context =>
                {
                    for (var i = 0; i < errors; i++) LogManager.GetLogger("Demo").Error("處理失敗");
                    if (failure != null) RequestLogContext.SetOutcome(context, SystemLogResults.Failed, failure);
                    context.RequestAborted.ThrowIfCancellationRequested();
                    return Task.CompletedTask;
                }).InvokeAsync(http);

                var entries = target.Logs.Select(line => System.Text.Json.JsonSerializer.Deserialize<SystemLogEntry>(line)).Where(entry => entry.Path == path).ToList();
                var request = Assert.Single(entries, entry => entry.Type == "request");
                Assert.Equal((result, message, level), (request.Result, request.Message, request.Level));
                Assert.Equal(errors, entries.Count(entry => entry.Type == "log" && entry.RequestId == request.RequestId));
            }
            finally
            {
                LogManager.Configuration = previous;
            }
        }

        /// <summary>以 Hangfire 實際的執行流程確認結果，以及排程中的錯誤帶有相同編號。</summary>
        [Fact]
        public void 排程執行結果寫入系統紀錄()
        {
            var previous = LogManager.Configuration;
            var target = new MemoryTarget { Layout = new NLog.Layouts.SimpleLayout("${system-log}") };
            var configuration = new LoggingConfiguration();
            configuration.AddRule(LogLevel.Info, LogLevel.Fatal, target);
            LogManager.Configuration = configuration;
            try
            {
                Perform(nameof(DemoJob.Finish));
                Perform(nameof(DemoJob.HandleErrorAsync));
                Assert.ThrowsAny<Exception>(() => Perform(nameof(DemoJob.Throw)));

                var entries = target.Logs.Select(line => System.Text.Json.JsonSerializer.Deserialize<SystemLogEntry>(line)).Where(entry => entry.Job == "測試排程").ToList();
                var jobs = entries.Where(entry => entry.Type == "job").ToList();
                Assert.Equal(new[] { "成功", "失敗", "錯誤" }, jobs.Select(entry => entry.Result));
                Assert.Equal(new[] { null, "執行期間有 1 筆錯誤", "中斷" }, jobs.Select(entry => entry.Message));
                Assert.All(jobs, entry => Assert.NotNull(entry.CostMs));
                Assert.Equal(3, jobs.Select(entry => entry.RequestId).Distinct().Count());
                Assert.Equal(jobs[1].RequestId, Assert.Single(entries, entry => entry.Type == "log" && entry.Message == "處理失敗").RequestId);
                Assert.Null(SystemLogWriter.Current);

                // 執行中停止時留下紀錄，結束後不再出現。
                Perform(nameof(DemoJob.StopSite));
                RunningOperations.WriteUnfinished();
                var unfinished = Assert.Single(target.Logs.Select(line => System.Text.Json.JsonSerializer.Deserialize<SystemLogEntry>(line)), entry => entry.Job == "測試排程" && entry.Result == "未完成");
                Assert.Equal(("job", "網站停止時仍在執行", "Warn"), (unfinished.Type, unfinished.Message, unfinished.Level));
            }
            finally
            {
                LogManager.Configuration = previous;
            }
        }

        /// <summary>以網站實際的 NLog.config 執行，排程錯誤只寫到排程紀錄檔，其他錯誤不受影響。</summary>
        [Fact]
        public void 排程錯誤寫入獨立的紀錄檔()
        {
            using var browser = TestSite.Browser();
            var marker = $"{Guid.NewGuid():N}";
            DemoJob.Reason = $"job-{marker}";

            Perform(nameof(DemoJob.HandleErrorAsync));
            LogManager.GetLogger("Hangfire.Demo").Error($"hangfire-{marker}");
            LogManager.GetLogger("Demo").Error($"web-{marker}");
            LogManager.GetLogger("Demo").For($"T'{marker}").Error("逐筆處理失敗");
            LogManager.Flush();

            var files = Directory.GetFiles(Path.Combine(Program.LogDirectory, $"{DateTime.Now:yyyy-MM-dd}", "Error")).ToDictionary(Path.GetFileName, ReadShared);
            var name = $"{DateTime.Now:yyyy-MM-dd}_Job.log";
            Assert.Contains($"| 測試排程 | DemoJob | 處理失敗 System.InvalidOperationException: job-{marker}", files[name]);
            Assert.Contains($"| Hangfire | Hangfire.Demo | hangfire-{marker}", files[name]);
            Assert.DoesNotContain($"web-{marker}", files[name]);
            var others = string.Concat(files.Where(file => file.Key != name).Select(file => file.Value));
            Assert.Contains($"web-{marker}", others);
            Assert.DoesNotContain($"web-{marker} [對象", others);
            Assert.Contains($"逐筆處理失敗 [對象 T'{marker}]", others);
            Assert.DoesNotContain($"job-{marker}", others);
            Assert.DoesNotContain($"hangfire-{marker}", others);
        }

        private static string ReadShared(string path)
        {
            using var reader = new StreamReader(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite));
            return reader.ReadToEnd();
        }

        private static List<SystemLogEntry> Read(DateTime from) => TestSite.Services.GetRequiredService<SystemLogOptions>() is var options
            ? new SystemLogQueryService(options).Read(new SystemLogFilter { From = from, To = DateTime.Now.AddMinutes(1) }, CancellationToken.None).ToList()
            : null;

        private static void Perform(string method)
        {
            var filters = new JobFilterProviderCollection(new FixedFilter());
            var connection = DispatchProxy.Create<IStorageConnection, FakeConnection>();
            var job = new BackgroundJob("1", new Job(typeof(DemoJob), typeof(DemoJob).GetMethod(method)), DateTime.UtcNow);
            new BackgroundJobPerformer(filters, new JobActivator()).Perform(new PerformContext(null, connection, job, new JobCancellationToken(false)));
        }

        private sealed class FixedFilter : IJobFilterProvider
        {
            public IEnumerable<JobFilter> GetFilters(Job job) => new[] { new JobFilter(new JobLogFilter(), JobFilterScope.Global, null) };
        }

        /// <summary>只回答定期排程的名稱，不使用資料庫。</summary>
        public class FakeConnection : DispatchProxy
        {
            protected override object Invoke(MethodInfo method, object[] arguments)
                => method.Name == nameof(IStorageConnection.GetJobParameter) && (string)arguments[1] == "RecurringJobId" ? "\"測試排程\"" : null;
        }

        public sealed class DemoJob
        {
            private static readonly Logger Logger = LogManager.GetLogger("DemoJob");

            public static string Reason { get; set; } = "原因";

            public void Finish()
            {
            }

            public async Task HandleErrorAsync()
            {
                await Task.Yield();
                Logger.Error(new InvalidOperationException(Reason), "處理失敗");
            }

            public void StopSite() => RunningOperations.WriteUnfinished();

            public void Throw() => throw new InvalidOperationException("中斷");
        }
    }
}
