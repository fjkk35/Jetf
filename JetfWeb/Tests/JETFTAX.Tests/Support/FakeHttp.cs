using JETFTAX.Controllers;
using JETFTAX.Infrastructure;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.IO;
using System.Text;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;

namespace JETFTAX.Tests.Support
{
    /// <summary>不需要 IIS 的要求環境，包含 Session、標頭、要求內容與輸出。</summary>
    internal sealed class FakeHttpContext : HttpContextBase
    {
        private readonly FakeRequest _request;
        private readonly FakeResponse _response = new FakeResponse();
        private readonly FakeSession _session = new FakeSession();

        public FakeHttpContext(string path = "~/", string method = "GET", string contentType = "", string body = "")
        {
            _request = new FakeRequest(path, method, contentType, body);
        }

        public override HttpRequestBase Request => _request;

        public override HttpResponseBase Response => _response;

        public override HttpSessionStateBase Session => _session;

        public override IDictionary Items { get; } = new Hashtable();

        public override object GetService(Type serviceType) => null;

        /// <summary>已寫出的回應內容。</summary>
        public string Output => _response.Output.ToString();

        /// <summary>設定為 jQuery 或 AngularJS 使用的 AJAX 要求。</summary>
        public FakeHttpContext AsAjax()
        {
            _request.Headers["X-Requested-With"] = "XMLHttpRequest";
            return this;
        }

        /// <summary>設定登入者與功能權限。</summary>
        public FakeHttpContext SignIn(params string[] authorities)
        {
            new MvcCurrentUser(this).SignIn("tester", "測試人員", new List<string> { "Search" }, new List<string>(authorities));
            return this;
        }

        private sealed class FakeRequest : HttpRequestBase
        {
            private readonly string _path;

            public FakeRequest(string path, string method, string contentType, string body)
            {
                _path = path;
                HttpMethod = method;
                ContentType = contentType;
                InputStream = new MemoryStream(Encoding.UTF8.GetBytes(body));
            }

            public override string HttpMethod { get; }

            public override string ContentType { get; set; }

            public override Stream InputStream { get; }

            public override NameValueCollection Headers { get; } = new NameValueCollection();

            public override NameValueCollection ServerVariables { get; } = new NameValueCollection();

            public override string ApplicationPath => "/";

            public override string AppRelativeCurrentExecutionFilePath => _path;

            public override string PathInfo => string.Empty;

            public override string RawUrl => _path.TrimStart('~');

            public override Uri Url => new Uri($"http://localhost{RawUrl}");

            public override string this[string key] => Headers[key];
        }

        private sealed class FakeResponse : HttpResponseBase
        {
            public override TextWriter Output { get; set; } = new StringWriter();

            public override NameValueCollection Headers { get; } = new NameValueCollection();

            public override int StatusCode { get; set; } = 200;

            public override string ContentType { get; set; }

            public override Encoding ContentEncoding { get; set; }

            public override bool SuppressFormsAuthenticationRedirect { get; set; }

            public override bool TrySkipIisCustomErrors { get; set; }

            public override void AddHeader(string name, string value) => Headers[name] = value;

            public override void AppendHeader(string name, string value) => Headers[name] = value;

            public override void Write(string text) => Output.Write(text);

            public override string ApplyAppPathModifier(string virtualPath) => virtualPath;
        }

        private sealed class FakeSession : HttpSessionStateBase
        {
            private readonly Dictionary<string, object> _values = new Dictionary<string, object>();

            public override object this[string name]
            {
                get => _values.TryGetValue(name, out var value) ? value : null;
                set => _values[name] = value;
            }

            public override string SessionID => "unit-test-session";

            public override void Remove(string name) => _values.Remove(name);
        }
    }

    /// <summary>測試用的 Controller，讓篩選器與結果可取得 ControllerContext。</summary>
    internal sealed class EmptyController : BaseController
    {
        /// <summary>以全站共用的設定輸出 JSON。</summary>
        public JsonResult WriteJson(object data) => Json(data);

        /// <summary>以全站共用的設定輸出 PDF。</summary>
        public ActionResult WritePdf(byte[] content, string fileName) => InlinePdf(content, fileName);

        /// <summary>以全站共用的設定輸出錯誤訊息。</summary>
        public ActionResult WriteError(int statusCode, string message) => ErrorContent(statusCode, message);

        public static ControllerContext CreateContext(HttpContextBase context)
        {
            var controller = new EmptyController();
            controller.ControllerContext = new ControllerContext(context, new RouteData(), controller);
            return controller.ControllerContext;
        }
    }
}
