using JETFTAX.Controllers;
using JETFTAX.Infrastructure;
using JETFTAX.Tests.Support;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.DependencyInjection;
using NLog;
using NLog.Config;
using NLog.Targets;
using Service.Services;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace JETFTAX.Tests
{
    /// <summary>驗證碼、要求紀錄、共用回應格式與 Log 清理。</summary>
    [Collection("NLog")]
    public sealed class WebInfrastructureTests
    {
        [Fact]
        public void 驗證碼依畫面分別保存五位數字()
        {
            var http = FakeHttp.Create();
            var controller = new CaptchaController(new CaptchaService())
            {
                ControllerContext = EmptyController.Context(http), TempData = http.RequestServices.GetRequiredService<ITempDataDictionaryFactory>().GetTempData(http)
            };

            var file = Assert.IsType<FileContentResult>(controller.GetValidateCode("Login"));
            controller.GetValidateCode("Other");

            Assert.Equal("image/jpeg", file.ContentType);
            Assert.Equal(new byte[] { 0xFF, 0xD8 }, file.FileContents.Take(2));
            Assert.Matches("^[0-9]{5}$", (string)controller.TempData["codeLogin"]);
            Assert.Matches("^[0-9]{5}$", (string)controller.TempData["codeOther"]);
        }

        [Fact]
        public void PDF在瀏覽器內開啟()
        {
            var controller = EmptyController.Create(FakeHttp.Create());

            var file = Assert.IsType<FileContentResult>(controller.WritePdf(new byte[] { 1 }, "稅單.pdf"));

            Assert.Equal("application/pdf", file.ContentType);
            // 標頭只能有英數字，中文檔名以 filename* 表示。
            Assert.Equal("inline; filename=__.pdf; filename*=UTF-8''%E7%A8%85%E5%96%AE.pdf", controller.Response.Headers["Content-Disposition"].ToString());
        }

        [Fact]
        public void 錯誤訊息帶狀態碼()
        {
            var controller = EmptyController.Create(FakeHttp.Create());

            Assert.Equal("查無貨號", Assert.IsType<ContentResult>(controller.WriteError(400, "查無貨號")).Content);
            Assert.Equal(400, controller.Response.StatusCode);
        }

        [Fact]
        public void 只清除超過三十天的日期資料夾()
        {
            var root = Path.Combine(Path.GetTempPath(), $"jetf-log-{Guid.NewGuid():N}");
            LogFolderCleaner.Clean(root, new DateTime(2026, 1, 10));
            try
            {
                foreach (var name in new[] { "2025-12-10", "2025-12-11", "2026-01-10", "其他" })
                    Directory.CreateDirectory(Path.Combine(root, name));

                LogFolderCleaner.Clean(root, new DateTime(2026, 1, 10));

                Assert.Equal(new[] { "2025-12-11", "2026-01-10", "其他" }, Directory.GetDirectories(root).Select(Path.GetFileName).OrderBy(name => name, StringComparer.Ordinal));
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        [Fact]
        public void 要求紀錄包含路徑參數與耗時()
        {
            var previous = LogManager.Configuration;
            var target = new MemoryTarget { Layout = "${message}" };
            var configuration = new LoggingConfiguration();
            configuration.AddRule(LogLevel.Debug, LogLevel.Fatal, target, "RequestTrace");
            LogManager.Configuration = configuration;
            try
            {
                var context = EmptyController.Context(FakeHttp.Create("/A/B", "POST").SignIn());
                var filters = new List<IFilterMetadata>();
                var filter = new RequestTraceFilter();

                filter.OnActionExecuting(new ActionExecutingContext(context, filters, new Dictionary<string, object>
                {
                    ["id"] = 5, ["empty"] = null, ["model"] = new { Name = "中文", Items = new[] { 1, 2 } }
                }, null));
                filter.OnActionExecuted(new ActionExecutedContext(context, filters, null));

                Assert.Equal("Request_Begin[Debug] - [POST] /A/B | Params={\"id\":5,\"model\":{\"Name\":\"中文\",\"Items\":[1,2]}}", target.Logs[0]);
                Assert.Matches(@"^Request_End\[Debug\] - \[POST\] /A/B \| cost: \d+ms$", target.Logs[1]);
            }
            finally
            {
                LogManager.Configuration = previous;
            }
        }
    }
}
