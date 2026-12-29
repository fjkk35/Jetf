using JETFTAX.Infrastructure;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Hosting;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

namespace JETFTAX.Tests.Support
{
    /// <summary>以網站實際的啟動設定在本機執行，全部測試共用。資料庫位址無效，只能測試不查詢資料庫的功能。</summary>
    internal static class TestSite
    {
        public const string ErrorHeader = "X-Test-Error";
        private const string RouteHeader = "X-Test-Route";
        private static readonly Lazy<WebApplication> Site = new Lazy<WebApplication>(Start);

        /// <summary>網站專案的資料夾。</summary>
        public static readonly string Root = Path.GetFullPath(Path.Combine(SourceDirectory(), @"..\..\..\JETFTAX"));

        public static IServiceProvider Services => Site.Value.Services;

        /// <summary>網站網址，沒有結尾斜線。</summary>
        public static string Url => Site.Value.Urls.First();

        /// <summary>尚未登入的瀏覽器，不自動跟隨導向。</summary>
        public static HttpClient Browser()
            => new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false }) { BaseAddress = new Uri(Url) };

        /// <summary>已登入的瀏覽器。</summary>
        public static async Task<HttpClient> SignedInBrowser(params string[] authorities)
        {
            var browser = Browser();
            (await browser.GetAsync($"/test/sign-in?authorities={string.Join(",", authorities)}")).EnsureSuccessStatusCode();
            return browser;
        }

        /// <summary>網址對應的 Controller、Action 與 id，不執行 Action；沒有對應時為 null。</summary>
        public static async Task<string> Route(string path)
        {
            using var browser = Browser();
            browser.DefaultRequestHeaders.Add(RouteHeader, "1");
            var response = await browser.GetAsync(path);
            return response.IsSuccessStatusCode ? await response.Content.ReadAsStringAsync() : null;
        }

        private static WebApplication Start()
        {
            TestSettings.Apply();
            // 測試不可呼叫外部網站：網站送出的 HTTP 要求一律轉到不存在的 Proxy，因此會失敗。
            HttpClient.DefaultProxy = new WebProxy("http://127.0.0.1:9");

            var site = Program.Build(new[] { "--urls", "http://127.0.0.1:0" }, Root);
            // 以下只存在於測試：直接登入、回報網址對應的 Action，以及帶有 ErrorHeader 時回報例外名稱。
            site.MapGet("/test/sign-in", (HttpContext context, string authorities) =>
                new MvcCurrentUser(context).SignIn("tester", "測試人員", new List<string> { "Search" }, authorities.Split(',').ToList()));
            site.Use((context, next) => context.Request.Headers.ContainsKey(RouteHeader) && context.GetEndpoint()?.Metadata.GetMetadata<ControllerActionDescriptor>() is ControllerActionDescriptor action
                ? context.Response.WriteAsync($"{action.ControllerName}/{action.ActionName}/{context.GetRouteValue("id")}")
                : next(context));
            site.Use(async (context, next) =>
            {
                try
                {
                    await next(context);
                }
                catch (Exception ex) when (context.Request.Headers.ContainsKey(ErrorHeader) && !context.Response.HasStarted)
                {
                    context.Response.Clear();
                    context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                    await context.Response.WriteAsync(ex.ToString());
                }
            });
            site.Start();
            return site;
        }

        private static string SourceDirectory([CallerFilePath] string path = null) => Path.GetDirectoryName(path);
    }
}
