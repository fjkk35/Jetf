using JETFTAX.Infrastructure;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Reflection;
using System.Web.Mvc;

namespace JETFTAX.Tests.Support
{
    /// <summary>以 MVC 實際的繫結流程，將前端送出的 JSON、表單或網址參數轉成 Action 參數。</summary>
    internal sealed class ActionRequest : ControllerActionInvoker
    {
        private readonly ControllerContext _context;

        private ActionRequest(FakeHttpContext http, string routeId = null)
        {
            _context = EmptyController.CreateContext(http);
            if (routeId != null) _context.RouteData.Values["id"] = routeId;

            // 與 Global.asax 相同：自訂的 JSON 來源排在最後，同名欄位以表單、路由及網址參數優先。
            _context.Controller.ValueProvider = new ValueProviderCollection(ValueProviderFactories.Factories
                .Where(factory => !(factory is JsonValueProviderFactory))
                .Append(new CustomJsonValueProviderFactory())
                .Select(factory => factory.GetValueProvider(_context))
                .Where(provider => provider != null).ToList());
        }

        /// <summary>繫結結果的錯誤紀錄。</summary>
        public ModelStateDictionary State => _context.Controller.ViewData.ModelState;

        public static ActionRequest Json(string json, NameValueCollection query = null)
            => new ActionRequest(new FakeHttpContext(method: "POST", contentType: "application/json; charset=utf-8", body: json, query: query));

        public static ActionRequest Form(NameValueCollection form, params FakeFile[] files)
            => new ActionRequest(new FakeHttpContext(method: "POST", contentType: files.Length > 0 ? "multipart/form-data" : "application/x-www-form-urlencoded; charset=UTF-8", form: form, files: files));

        public static ActionRequest Query(NameValueCollection query, string routeId = null)
            => new ActionRequest(new FakeHttpContext(query: query), routeId);

        /// <summary>繫結 Action 的全部參數。</summary>
        public IDictionary<string, object> Bind(MethodInfo action)
            => GetParameterValues(_context, new ReflectedActionDescriptor(action, action.Name, new ReflectedControllerDescriptor(action.ReflectedType)));

        /// <summary>繫結單一參數。</summary>
        public object Bind(Type type, string name) => GetParameterValue(_context, new BindingParameter(type, name));

        /// <summary>繫結單一參數。</summary>
        public T Bind<T>(string name) => (T)Bind(typeof(T), name);

        /// <summary>只有名稱與型別的參數。</summary>
        private sealed class BindingParameter : ParameterDescriptor
        {
            public BindingParameter(Type type, string name)
            {
                ParameterType = type;
                ParameterName = name;
            }

            public override ActionDescriptor ActionDescriptor => null;

            public override string ParameterName { get; }

            public override Type ParameterType { get; }
        }
    }
}
