using JETFTAX.Hubs;
using JETFTAX.Infrastructure;
using JETFTAX.Tests.Support;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Service.EnumTax;
using Service.Services.ShipmentInboundProcess.Domain;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.WebSockets;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace JETFTAX.Tests
{
    /// <summary>啟動網站後以瀏覽器的方式操作：開啟頁面、登入狀態、公開檔案、上傳與即時通知。</summary>
    public class SiteTests
    {
        private static readonly Regex LocalFile = new Regex(@"<(?:script|link|img)\b[^>]*?\b(?:src|href)=""(/[^/""][^""]*)""");
        private static readonly Regex UnresolvedUrl = new Regex(@"=\s*[""']~/[^""']*");

        /// <summary>顯示前會連線到 LINE 或 FTP 的頁面，不可在測試中開啟。</summary>
        private static readonly string[] ExternalPages = { "LineLogin/PhoneBind", "Cargo/CargoSignReceipt" };

        /// <summary>開啟全部頁面，並確認頁面載入的 JS、CSS 與圖片都存在。需要查詢資料庫的頁面只能執行到連線為止。</summary>
        [Fact]
        public async Task 全部頁面都能開啟且載入的檔案都存在()
        {
            using var browser = await TestSite.SignedInBrowser(Enum.GetNames(typeof(Authority)));
            browser.DefaultRequestHeaders.Add(TestSite.ErrorHeader, "1");
            var pages = Pages().ToList();
            var errors = new ConcurrentBag<string>();
            var files = new ConcurrentDictionary<string, string>();
            var opened = 0;

            await Parallel.ForEachAsync(pages, new ParallelOptions { MaxDegreeOfParallelism = 8 }, async (page, cancellation) =>
            {
                using var response = await browser.GetAsync($"/{page}", cancellation);
                var html = await response.Content.ReadAsStringAsync(cancellation);
                if (response.StatusCode == HttpStatusCode.InternalServerError && html.Contains("SqlClient")) return;
                if (response.StatusCode != HttpStatusCode.OK)
                {
                    errors.Add($"{page}：{(int)response.StatusCode} {html.Split('\n')[0]}");
                    return;
                }

                Interlocked.Increment(ref opened);
                foreach (Match url in UnresolvedUrl.Matches(html)) errors.Add($"{page}：網址沒有轉換 {url.Value}");
                foreach (Match file in LocalFile.Matches(html)) files.TryAdd(WebUtility.HtmlDecode(file.Groups[1].Value), page);
            });
            foreach (var (file, page) in files)
            {
                using var response = await browser.GetAsync(file);
                if (response.StatusCode != HttpStatusCode.OK || response.Content.Headers.ContentLength == 0) errors.Add($"{page}：找不到 {file}");
            }

            Assert.Empty(errors.OrderBy(error => error, StringComparer.Ordinal));
            Assert.True(opened > 130 && files.Count > 30, $"只開啟 {opened} 個頁面、檢查 {files.Count} 個檔案");
        }

        [Fact]
        public void 合併檔的來源檔案都存在()
        {
            var assets = TestSite.Services.GetRequiredService<StaticAssets>();
            Assert.Empty(BundleConfig.Bundles.SelectMany(bundle => assets.Files(bundle.Value)).Where(file => !File.Exists(Path.Combine(TestSite.Root, file))));
            Assert.All(BundleConfig.Bundles.Keys, path => Assert.NotEmpty(assets.GetBundle(path).Content));
        }

        [Fact]
        public async Task 合併檔可由網址載入()
        {
            using var browser = TestSite.Browser();
            foreach (var path in BundleConfig.Bundles.Keys)
            {
                using var response = await browser.GetAsync(path.Substring(1));
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                Assert.Equal(path.StartsWith("~/bundles/", StringComparison.Ordinal) ? "text/javascript" : "text/css", response.Content.Headers.ContentType.MediaType);
            }
        }

        /// <summary>設定檔含有密碼與金鑰，上傳檔與範例檔只能登入後由下載功能取得。</summary>
        [Theory]
        [InlineData("appsettings.json")]
        [InlineData("appsettings.Test.json")]
        [InlineData("appsettings.Production.json")]
        [InlineData("NLog.config")]
        [InlineData("JETFTAX.csproj")]
        [InlineData("Program.cs")]
        [InlineData("Views/Account/Login.cshtml")]
        [InlineData("App_Data/AiKnowledge/G類資料上傳.md")]
        [InlineData("Scripts/%2e%2e/appsettings.json")]
        [InlineData("Scripts/..%5cappsettings.json")]
        [InlineData("Download/上傳銷艙率範例.xlsx")]
        [InlineData("UploadFIle/1.txt")]
        public async Task 未公開的檔案無法由網址讀取(string path)
        {
            using var browser = await TestSite.SignedInBrowser(Enum.GetNames(typeof(Authority)));
            Assert.Equal(HttpStatusCode.NotFound, (await browser.GetAsync($"/{path}")).StatusCode);
        }

        [Fact]
        public async Task 登入後才能使用且登出後立即失效()
        {
            using var visitor = TestSite.Browser();
            var redirect = await visitor.GetAsync("/SearchCargo/Index");
            Assert.Equal((HttpStatusCode.Redirect, "/Account/Login"), (redirect.StatusCode, redirect.Headers.Location.OriginalString));

            using var browser = await TestSite.SignedInBrowser();
            Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/AccessDenied/Index")).StatusCode);
            var denied = await browser.GetAsync("/SeaClearanceFee/Index");
            Assert.Equal((HttpStatusCode.Redirect, "/AccessDenied"), (denied.StatusCode, denied.Headers.Location.OriginalString.Replace("/Index", string.Empty)));

            await browser.GetAsync("/Account/LogOff");
            Assert.Equal("/Account/Login", (await browser.GetAsync("/AccessDenied/Index")).Headers.Location?.OriginalString);
        }

        /// <summary>測試站與正式站放在同一台主機時，瀏覽器會把 Cookie 送給兩站；名稱相同就會互相登出。</summary>
        [Fact]
        public void 登入Cookie名稱依站別區分()
        {
            var name = TestSite.Services.GetRequiredService<IOptions<SessionOptions>>().Value.Cookie.Name;

            Assert.Equal($"JETF.Session.{TestSite.Services.GetRequiredService<IHostEnvironment>().EnvironmentName}", name);
        }

        [Fact]
        public async Task 範例檔登入後可下載且不可讀取其他資料夾()
        {
            using var browser = await TestSite.SignedInBrowser(Enum.GetNames(typeof(Authority)));

            var file = await browser.GetAsync("/Download/DownloadExample?filePath=上傳銷艙率範例.xlsx&fileName=上傳銷艙率範例.xlsx");
            Assert.Equal("上傳銷艙率範例.xlsx", file.Content.Headers.ContentDisposition.FileNameStar);
            Assert.Equal(await File.ReadAllBytesAsync(Path.Combine(TestSite.Root, "Download", "上傳銷艙率範例.xlsx")), await file.Content.ReadAsByteArrayAsync());

            Assert.NotEqual(HttpStatusCode.OK, (await browser.GetAsync("/Download/DownloadExample?filePath=..\\appsettings.json&fileName=a")).StatusCode);
        }

        [Fact]
        public async Task 上傳檔案()
        {
            using var browser = await TestSite.SignedInBrowser(Enum.GetNames(typeof(Authority)));
            using var form = new MultipartFormDataContent { { new ByteArrayContent(new byte[] { 1 }), "file", "a.txt" } };

            var response = await browser.PostAsync("/SeaUnboxingRecord/Upload", form);

            Assert.Contains("副檔名需為xlsx", await response.Content.ReadAsStringAsync());
        }

        /// <summary>缺少必要的編號時不可當成 0 繼續執行。</summary>
        [Fact]
        public async Task 缺少必要參數時不執行Action()
        {
            using var browser = await TestSite.SignedInBrowser(Enum.GetNames(typeof(Authority)));
            browser.DefaultRequestHeaders.Add(TestSite.ErrorHeader, "1");
            var action = SiteActions.WithParameters.First(method => method.IsDefined(typeof(HttpGetAttribute)) &&
                method.GetParameters().Any(parameter => parameter.ParameterType == typeof(int) && !parameter.HasDefaultValue));

            var response = await browser.GetAsync($"/{action.ReflectedType.Name.Replace("Controller", string.Empty)}/{action.Name}");

            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
            Assert.StartsWith("System.ArgumentException: 缺少必要參數", await response.Content.ReadAsStringAsync());
        }

        /// <summary>貨件回倉處理畫面使用的即時更新，欄位名稱須維持原本的大小寫。</summary>
        [Fact]
        public async Task 即時通知會送到已開啟的畫面()
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            using var socket = new ClientWebSocket();
            socket.Options.Proxy = null;
            await socket.ConnectAsync(new Uri($"{TestSite.Url.Replace("http:", "ws:")}/signalr/main"), timeout.Token);
            await socket.SendAsync(Encoding.UTF8.GetBytes("{\"protocol\":\"json\",\"version\":1}\u001e"), WebSocketMessageType.Text, true, timeout.Token);
            Assert.Equal("{}", await Receive(socket, timeout.Token));

            TestSite.Services.GetRequiredService<MainHubNotifier>().BroadcastRowUpdated(new ShipmentInboundProcessModel { TrackingNo = "A1" });

            string message;
            do message = await Receive(socket, timeout.Token);
            while (message == "{\"type\":6}"); // 連線確認訊息。
            Assert.Contains("\"target\":\"ShipmentInboundProcessRowUpdated\"", message);
            Assert.Contains("\"TrackingNo\":\"A1\"", message);
        }

        private static async Task<string> Receive(ClientWebSocket socket, CancellationToken cancellation)
        {
            var text = new StringBuilder();
            var buffer = new byte[8192];
            while (text.Length == 0 || text[text.Length - 1] != '\u001e')
            {
                var result = await socket.ReceiveAsync(buffer, cancellation);
                text.Append(Encoding.UTF8.GetString(buffer, 0, result.Count));
            }

            return text.ToString().TrimEnd('\u001e');
        }

        /// <summary>有同名檢視、不需要編號即可由網址開啟的 Action。Debug 組態的登入頁會自動登入並轉頁，因此不列入。</summary>
        private static IEnumerable<string> Pages()
            => SiteActions.Controllers.SelectMany(controller => SiteActions.Of(controller)
                    .Where(method => !method.GetCustomAttributes<HttpMethodAttribute>().Any() || method.IsDefined(typeof(HttpGetAttribute)))
                    .Where(method => method.GetParameters().All(parameter => parameter.HasDefaultValue || !parameter.ParameterType.IsValueType || Nullable.GetUnderlyingType(parameter.ParameterType) != null))
                    .Select(method => $"{controller.Name.Replace("Controller", string.Empty)}/{method.Name}"))
                .Distinct()
                .Where(page => page != "Account/Login" && !ExternalPages.Contains(page) && File.Exists(Path.Combine(TestSite.Root, "Views", $"{page}.cshtml")));
    }
}
