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

        public FakeHttpContext(string path = "~/", string method = "GET", string contentType = "", string body = "",
            NameValueCollection form = null, NameValueCollection query = null, params FakeFile[] files)
        {
            _request = new FakeRequest(path, method, contentType, body, new FakeValues(form, query), new FakeFiles(files));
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
            private readonly FakeValues _values;

            public FakeRequest(string path, string method, string contentType, string body, FakeValues values, FakeFiles files)
            {
                _path = path;
                _values = values;
                Files = files;
                HttpMethod = method;
                ContentType = contentType;
                InputStream = new MemoryStream(Encoding.UTF8.GetBytes(body));
            }

            public override string HttpMethod { get; }

            public override string ContentType { get; set; }

            public override Stream InputStream { get; }

            public override NameValueCollection Form => _values.Form;

            public override NameValueCollection QueryString => _values.QueryString;

            public override UnvalidatedRequestValuesBase Unvalidated => _values;

            public override HttpFileCollectionBase Files { get; }

            public override NameValueCollection Headers { get; } = new NameValueCollection();

            public override NameValueCollection ServerVariables { get; } = new NameValueCollection();

            public override string ApplicationPath => "/";

            public override string AppRelativeCurrentExecutionFilePath => _path;

            public override string PathInfo => string.Empty;

            public override string RawUrl => _path.TrimStart('~');

            public override Uri Url => new Uri($"http://localhost{RawUrl}");

            public override string this[string key] => Headers[key];
        }

        private sealed class FakeValues : UnvalidatedRequestValuesBase
        {
            public FakeValues(NameValueCollection form, NameValueCollection query)
            {
                Form = form ?? new NameValueCollection();
                QueryString = query ?? new NameValueCollection();
            }

            public override NameValueCollection Form { get; }

            public override NameValueCollection QueryString { get; }
        }

        private sealed class FakeFiles : HttpFileCollectionBase
        {
            private readonly FakeFile[] _files;

            public FakeFiles(FakeFile[] files)
            {
                _files = files;
            }

            public override string[] AllKeys => Array.ConvertAll(_files, file => file.Key);

            public override int Count => _files.Length;

            public override HttpPostedFileBase this[int index] => _files[index];

            public override HttpPostedFileBase this[string name] => Array.Find(_files, file => string.Equals(file.Key, name, StringComparison.OrdinalIgnoreCase));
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

    /// <summary>上傳檔案；沒有選檔時，瀏覽器會送出沒有檔名的空檔案。</summary>
    internal sealed class FakeFile : HttpPostedFileBase
    {
        public FakeFile(string key, string fileName, string content = "內容")
        {
            Key = key;
            FileName = fileName;
            InputStream = new MemoryStream(Encoding.UTF8.GetBytes(content));
        }

        /// <summary>表單欄位名稱。</summary>
        public string Key { get; }

        public override string FileName { get; }

        public override Stream InputStream { get; }

        public override int ContentLength => (int)InputStream.Length;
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
