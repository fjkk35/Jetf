using JETFTAX.Infrastructure;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Web.Mvc;

namespace JETFTAX.Tests.Support
{
    /// <summary>以 MVC 實際的繫結流程，將前端送出的 JSON 轉成 Action 參數。</summary>
    internal sealed class JsonRequest : ControllerActionInvoker
    {
        private readonly ControllerContext _context;

        private JsonRequest(string json)
        {
            _context = EmptyController.CreateContext(new FakeHttpContext(method: "POST", contentType: "application/json; charset=utf-8", body: json));
            _context.Controller.ValueProvider = new ValueProviderCollection(new List<IValueProvider>
            {
                new CustomJsonValueProviderFactory().GetValueProvider(_context) ?? new ValueProviderCollection()
            });
        }

        /// <summary>繫結 Action 的全部參數。</summary>
        public static IDictionary<string, object> Bind(MethodInfo action, string json, out ModelStateDictionary state)
        {
            var request = new JsonRequest(json);
            var descriptor = new ReflectedActionDescriptor(action, action.Name, new ReflectedControllerDescriptor(action.ReflectedType));
            state = request._context.Controller.ViewData.ModelState;
            return request.GetParameterValues(request._context, descriptor);
        }

        /// <summary>繫結單一參數。</summary>
        public static object Bind(Type type, string name, string json, out ModelStateDictionary state)
        {
            var request = new JsonRequest(json);
            var parameter = new BindingParameter(type, name);
            state = request._context.Controller.ViewData.ModelState;
            return request.GetParameterValue(request._context, parameter);
        }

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
