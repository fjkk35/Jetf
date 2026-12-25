using JETFTAX.Controllers;
using JETFTAX.Infrastructure;
using JETFTAX.Tests.Support;
using NLog;
using NLog.Config;
using NLog.Targets;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using System.Web.Routing;
using Xunit;

namespace JETFTAX.Tests
{
    /// <summary>驗證碼與要求紀錄。</summary>
    public sealed class WebInfrastructureTests
    {
        [Fact]
        public void 驗證碼依畫面分別保存五位數字()
        {
            var controller = new CaptchaController();
            controller.ControllerContext = new ControllerContext(new FakeHttpContext(), new RouteData(), controller);

            var file = Assert.IsType<FileContentResult>(controller.GetValidateCode("Login"));
            controller.GetValidateCode("Other");

            Assert.Equal("image/jpeg", file.ContentType);
            Assert.Equal(new byte[] { 0xFF, 0xD8 }, file.FileContents.Take(2));
            Assert.Matches("^[0-9]{5}$", (string)controller.TempData["codeLogin"]);
            Assert.Matches("^[0-9]{5}$", (string)controller.TempData["codeOther"]);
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
                var context = EmptyController.CreateContext(new FakeHttpContext("~/A/B", "POST").SignIn());
                var action = new ReflectedActionDescriptor(typeof(CaptchaController).GetMethod(nameof(CaptchaController.GetValidateCode)), "B", new ReflectedControllerDescriptor(typeof(CaptchaController)));
                var filter = new RequestTraceFilter();

                filter.OnActionExecuting(new ActionExecutingContext(context, action, new Dictionary<string, object>
                {
                    ["id"] = 5, ["empty"] = null, ["model"] = new { Name = "中文", Items = new[] { 1, 2 } }
                }));
                filter.OnActionExecuted(new ActionExecutedContext(context, action, false, null));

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
