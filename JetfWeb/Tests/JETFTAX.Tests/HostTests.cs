using JETFTAX.Controllers;
using JETFTAX.Extensions;
using JETFTAX.Infrastructure;
using JETFTAX.Tests.Support;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Service;
using Service.Data;
using Service.Models;
using Service.Services;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Xunit;

namespace JETFTAX.Tests
{
    /// <summary>路由、依賴注入，以及全部 Action 的網址、HTTP 方法與權限。</summary>
    public class HostTests
    {
        [Theory]
        [InlineData("/", "Account/Login/")]
        [InlineData("/login/sso", "Account/SsoLogin/")]
        [InlineData("/searchcargo/index", "SearchCargo/Index/")]
        [InlineData("/SearchCargo/Index/5", "SearchCargo/Index/5")]
        [InlineData("/SearchCargo", null)] // 沒有寫 Action 時使用 Login，這個 Controller 沒有 Login。
        public async Task 網址對應(string path, string expected) => Assert.Equal(expected, await TestSite.Route(path));

        /// <summary>頁面以「Controller/方法名稱」組出網址，包含 Async 結尾的方法。</summary>
        [Fact]
        public async Task 全部Action都能以方法名稱開啟()
        {
            var actions = SiteActions.Controllers.SelectMany(controller => SiteActions.Of(controller)
                .Where(method => !method.GetCustomAttributes<HttpMethodAttribute>().Any() || method.IsDefined(typeof(HttpGetAttribute)))
                .Select(method => $"{controller.Name.Replace("Controller", string.Empty)}/{method.Name}")).Distinct().ToList();

            var routes = await Task.WhenAll(actions.Select(action => TestSite.Route($"/{action}")));

            Assert.True(actions.Count > 300, $"只檢查到 {actions.Count} 個 Action");
            Assert.Empty(actions.Zip(routes).Where(item => item.Second != $"{item.First}/").Select(item => $"{item.First} 對應到 {item.Second}"));
        }

        /// <summary>通知要和入庫、出庫資料在同一個交易存檔。</summary>
        [Fact]
        public void 捷利倉庫通知與倉庫作業使用同一個DbContext()
        {
            using (var scope = TestSite.Services.CreateScope())
            {
                scope.ServiceProvider.GetRequiredService<SjlWarehouseNoticeService>()
                    .AddInboundNotices(new ShipmentInboundEntity { Id = 7, DataType = "海運", CustCode = "CN00060" });

                var notice = Assert.Single(scope.ServiceProvider.GetRequiredService<JetfDbContext>().SjlWarehouseNotices.Local);
                Assert.Equal(7, notice.ShipmentInboundId);
            }
        }

        /// <summary>內容無法辨識時不執行，避免誤傳資料給外部系統。</summary>
        [Theory]
        [InlineData("true", true)]
        [InlineData("True", true)]
        [InlineData("false", false)]
        [InlineData("1", false)]
        public void 只有設定為true才執行排程(string value, bool expected)
        {
            _ = TestSite.Services; // 先完成網站啟動，避免啟動時讀到這裡暫時改變的設定。
            Environment.SetEnvironmentVariable("JETF_HangfireEnabled", value);
            try
            {
                Assert.Equal(expected, JetfSettings.HangfireEnabled);
            }
            finally
            {
                Environment.SetEnvironmentVariable("JETF_HangfireEnabled", "false");
            }
        }

        /// <summary>內部 SQL Server 沒有受信任的憑證，預設加密會連不上。</summary>
        [Theory]
        [InlineData("", "Optional")]
        [InlineData(";Encrypt=False", "Optional")]
        [InlineData(";Encrypt=True;TrustServerCertificate=True", "Mandatory")]
        public void 連線字串沒有指定時不加密(string option, string expected)
        {
            _ = TestSite.Services; // 先完成網站啟動，避免啟動時讀到這裡暫時改變的設定。
            Environment.SetEnvironmentVariable("JETF_AiReadOnlyConnection", $"Server=unit-test.invalid;Database=jetf{option}");
            try
            {
                var connection = new SqlConnectionStringBuilder(JetfSettings.AiReadOnlyConnection);

                Assert.Equal(expected == "Optional" ? SqlConnectionEncryptOption.Optional : SqlConnectionEncryptOption.Mandatory, connection.Encrypt);
                Assert.Equal("unit-test.invalid", connection.DataSource);
            }
            finally
            {
                Environment.SetEnvironmentVariable("JETF_AiReadOnlyConnection", null);
            }
        }

        /// <summary>正式站發行後要自動執行排程；本機預設連到正式資料庫，和測試站都不可跟著執行。</summary>
        [Theory]
        [InlineData("Development", "False")]
        [InlineData("Test", "False")]
        [InlineData("Production", "True")]
        public void 只有正式站的設定檔開啟排程(string environment, string expected)
        {
            var settings = new ConfigurationBuilder()
                .AddJsonFile(Path.Combine(TestSite.Root, "appsettings.json"))
                .AddJsonFile(Path.Combine(TestSite.Root, $"appsettings.{environment}.json"))
                .Build();

            Assert.Equal(expected, settings["HangfireEnabled"]);
        }

        [Fact]
        public void 產生網址()
        {
            var http = FakeHttp.Create();
            http.SetEndpoint(new Endpoint(null, null, null));
            var url = TestSite.Services.GetRequiredService<IUrlHelperFactory>().GetUrlHelper(EmptyController.Context(http));

            Assert.Equal("/SearchCargo/Index", url.Action("Index", "SearchCargo"));
            Assert.Equal("/SearchCargo/Index/5?name=A", url.Action("Index", "SearchCargo", new { id = 5, name = "A" }));
            Assert.Equal("/login/sso", url.Action("SsoLogin", "Account"));
        }

        [Fact]
        public void 全部Controller都能由容器建立() => ResolveAll(SiteActions.Controllers);

        [Fact]
        public void 全部排程服務都能在背景作用域建立()
        {
            var jobs = typeof(_BaseService).Assembly.GetTypes()
                .Where(type => type.Name.EndsWith("JobService", StringComparison.Ordinal) && type.IsClass && !type.IsAbstract)
                .Append(typeof(Service.Files.DownloadFileStore)).ToArray();

            Assert.True(jobs.Length > 10);
            ResolveAll(jobs);
        }

        [Fact]
        public void 全部Action的方法與權限不變()
        {
            var lines = SiteActions.Controllers.SelectMany(controller => SiteActions.Of(controller)
                .Select(method => Describe(controller, method)))
                .OrderBy(line => line, StringComparer.Ordinal);

            Snapshot.Match("actions.txt", string.Join("\n", lines), ProjectDirectory());
        }

        [Fact]
        public void 全部Controller都使用共用基底()
            => Assert.Empty(SiteActions.Controllers.Where(type => !typeof(BaseController).IsAssignableFrom(type)).Select(type => type.Name));

        [Fact]
        public void 選項與下載結果()
        {
            var item = Assert.Single(new[] { new OptionModel { Text = "文字", Value = "值" } }.ToSelectListItems());
            Assert.Equal(("文字", "值"), (item.Text, item.Value));

            var file = new byte[] { 1 }.ExcelDownload("報表.xlsx");
            Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", file.ContentType);
            Assert.Equal("報表.xlsx", file.FileDownloadName);
            Assert.IsType<NotFoundResult>(((Stream)null).DownloadAttachment("a.txt"));
        }

        private static void ResolveAll(IEnumerable<Type> types)
        {
            var errors = new List<string>();
            foreach (var type in types)
            {
                using var scope = TestSite.Services.CreateScope();
                try
                {
                    scope.ServiceProvider.GetRequiredService(type);
                }
                catch (Exception ex)
                {
                    errors.Add($"{type.Name}：{ex.GetBaseException().Message}");
                }
            }

            Assert.Empty(errors);
        }

        /// <summary>格式為「Controller/Action(參數) [HTTP 方法] 權限」。</summary>
        private static string Describe(Type controller, MethodInfo method)
        {
            var parameters = string.Join(", ", method.GetParameters().Select(parameter => $"{TypeName(parameter.ParameterType)} {parameter.Name}"));
            var verbs = method.GetCustomAttributes<HttpMethodAttribute>()
                .Select(attribute => attribute.GetType().Name.Replace("Attribute", string.Empty)).OrderBy(name => name, StringComparer.Ordinal).ToList();
            var filters = AuthorizationNames(controller.GetCustomAttributesData()).Concat(AuthorizationNames(method.GetCustomAttributesData())).ToList();
            return $"{controller.Name.Replace("Controller", string.Empty)}/{method.Name}({parameters}) [{(verbs.Count == 0 ? "Any" : string.Join(",", verbs))}] {(filters.Count == 0 ? "僅需登入" : string.Join(" + ", filters))}";
        }

        private static IEnumerable<string> AuthorizationNames(IList<CustomAttributeData> attributes)
        {
            return attributes
                .Where(attribute => typeof(IAuthorizationFilter).IsAssignableFrom(attribute.AttributeType) || attribute.AttributeType == typeof(ValidateAntiForgeryTokenAttribute) ||
                                    attribute.AttributeType == typeof(AllowAnonymousAttribute))
                .Select(attribute =>
                {
                    var roles = attribute.ConstructorArguments
                        .SelectMany(argument => argument.Value is IEnumerable<CustomAttributeTypedArgument> items ? items : new[] { argument })
                        .Select(argument => argument.ArgumentType.IsEnum ? Enum.GetName(argument.ArgumentType, argument.Value) : argument.Value?.ToString());
                    return $"{attribute.AttributeType.Name.Replace("Attribute", string.Empty)}({string.Join("|", roles)})";
                })
                .OrderBy(name => name, StringComparer.Ordinal);
        }

        private static string TypeName(Type type)
        {
            if (type.IsArray) return $"{TypeName(type.GetElementType())}[]";
            return type.IsGenericType
                ? $"{type.Name.Split('`')[0]}<{string.Join(", ", type.GetGenericArguments().Select(TypeName))}>"
                : type.Name;
        }

        private static string ProjectDirectory([CallerFilePath] string path = null) => Path.GetDirectoryName(path);
    }
}
