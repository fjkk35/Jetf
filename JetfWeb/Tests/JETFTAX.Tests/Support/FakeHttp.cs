using JETFTAX.Controllers;
using JETFTAX.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace JETFTAX.Tests.Support
{
    /// <summary>不經過網路的要求環境，包含 Session、標頭、要求內容與輸出。服務使用網站實際的設定。</summary>
    internal static class FakeHttp
    {
        public static HttpContext Create(string path = "/", string method = "GET", string contentType = null, byte[] body = null, QueryString query = default)
        {
            var context = new DefaultHttpContext { RequestServices = TestSite.Services.CreateScope().ServiceProvider };
            context.Features.Set<ISessionFeature>(new FakeSessionFeature());
            context.Request.Scheme = "http";
            context.Request.Host = new HostString("localhost");
            context.Request.Path = path;
            context.Request.Method = method;
            context.Request.ContentType = contentType;
            context.Request.QueryString = query;
            context.Request.Body = new MemoryStream(body ?? Array.Empty<byte>());
            context.Response.Body = new MemoryStream();
            return context;
        }

        /// <summary>設定為 jQuery 或 AngularJS 使用的 AJAX 要求。</summary>
        public static HttpContext AsAjax(this HttpContext context)
        {
            context.Request.Headers["X-Requested-With"] = "XMLHttpRequest";
            return context;
        }

        /// <summary>設定登入者與功能權限。</summary>
        public static HttpContext SignIn(this HttpContext context, params string[] authorities)
        {
            new MvcCurrentUser(context).SignIn("tester", "測試人員", new List<string> { "Search" }, new List<string>(authorities));
            return context;
        }

        /// <summary>執行結果並取得寫出的內容。</summary>
        public static string Execute(this IActionResult result, ActionContext context)
        {
            result.ExecuteResultAsync(context).GetAwaiter().GetResult();
            return Encoding.UTF8.GetString(((MemoryStream)context.HttpContext.Response.Body).ToArray());
        }

        private sealed class FakeSessionFeature : ISessionFeature
        {
            public ISession Session { get; set; } = new FakeSession();
        }

        private sealed class FakeSession : ISession
        {
            private readonly Dictionary<string, byte[]> _values = new Dictionary<string, byte[]>();

            public bool IsAvailable => true;

            public string Id => "unit-test-session";

            public IEnumerable<string> Keys => _values.Keys;

            public void Clear() => _values.Clear();

            public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

            public Task LoadAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

            public void Remove(string key) => _values.Remove(key);

            public void Set(string key, byte[] value) => _values[key] = value;

            public bool TryGetValue(string key, out byte[] value) => _values.TryGetValue(key, out value);
        }
    }

    /// <summary>上傳檔案；沒有選檔時，瀏覽器會送出沒有檔名的空檔案。Key 為表單欄位名稱。</summary>
    internal sealed record FakeFile(string Key, string FileName, string Content = "內容");

    /// <summary>測試用的 Controller，讓篩選器與結果可取得 ControllerContext。</summary>
    [NonController]
    internal sealed class EmptyController : BaseController
    {
        /// <summary>以全站共用的設定輸出 PDF。</summary>
        public ActionResult WritePdf(byte[] content, string fileName) => InlinePdf(content, fileName);

        /// <summary>以全站共用的設定輸出錯誤訊息。</summary>
        public ActionResult WriteError(int statusCode, string message) => ErrorContent(statusCode, message);

        public static EmptyController Create(HttpContext context) => new EmptyController { ControllerContext = Context(context) };

        public static ControllerContext Context(HttpContext context)
            => new ControllerContext { HttpContext = context, RouteData = new RouteData(), ActionDescriptor = new ControllerActionDescriptor() };
    }
}
