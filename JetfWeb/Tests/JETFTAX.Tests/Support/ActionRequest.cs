using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;

namespace JETFTAX.Tests.Support
{
    /// <summary>以網站實際的設定與繫結流程，將前端送出的 JSON、表單或網址參數轉成 Action 參數。</summary>
    internal sealed class ActionRequest
    {
        private const string Boundary = "unit-test-boundary";
        private static readonly Lazy<Dictionary<MethodInfo, ControllerActionDescriptor>> Actions = new Lazy<Dictionary<MethodInfo, ControllerActionDescriptor>>(() =>
            Service<IActionDescriptorCollectionProvider>().ActionDescriptors.Items.OfType<ControllerActionDescriptor>()
                .GroupBy(action => action.MethodInfo).ToDictionary(group => group.Key, group => group.First()));

        private readonly ControllerContext _context;
        private readonly IValueProvider _values;

        private ActionRequest(HttpContext http, string routeId = null)
        {
            _context = EmptyController.Context(http);
            if (routeId != null) _context.RouteData.Values["id"] = routeId;
            _values = CompositeValueProvider.CreateAsync(_context, Service<IOptions<MvcOptions>>().Value.ValueProviderFactories).GetAwaiter().GetResult();
        }

        /// <summary>繫結結果的錯誤紀錄。</summary>
        public ModelStateDictionary State => _context.ModelState;

        public static ActionRequest Json(string json, NameValueCollection query = null)
            => new ActionRequest(FakeHttp.Create(method: "POST", contentType: "application/json; charset=utf-8", body: Encoding.UTF8.GetBytes(json), query: ToQuery(query)));

        public static ActionRequest Form(NameValueCollection form, params FakeFile[] files)
            => new ActionRequest(files.Length > 0
                ? FakeHttp.Create(method: "POST", contentType: $"multipart/form-data; boundary={Boundary}", body: Multipart(form, files))
                : FakeHttp.Create(method: "POST", contentType: "application/x-www-form-urlencoded; charset=UTF-8",
                    body: Encoding.UTF8.GetBytes(string.Join("&", Pairs(form).Select(field => $"{WebUtility.UrlEncode(field.Key)}={WebUtility.UrlEncode(field.Value)}")))));

        public static ActionRequest Query(NameValueCollection query, string routeId = null)
            => new ActionRequest(FakeHttp.Create(query: ToQuery(query)), routeId);

        /// <summary>繫結 Action 的全部參數。</summary>
        public IDictionary<string, object> Bind(MethodInfo action)
        {
            _context.ActionDescriptor = Actions.Value[action];
            var metadata = (ModelMetadataProvider)Service<IModelMetadataProvider>();
            return _context.ActionDescriptor.Parameters.Cast<ControllerParameterDescriptor>()
                .ToDictionary(parameter => parameter.Name, parameter => Bind(parameter, metadata.GetMetadataForParameter(parameter.ParameterInfo)));
        }

        /// <summary>繫結單一參數。</summary>
        public object Bind(Type type, string name)
            => Bind(new ParameterDescriptor { Name = name, ParameterType = type }, Service<IModelMetadataProvider>().GetMetadataForType(type));

        /// <summary>繫結單一參數。</summary>
        public T Bind<T>(string name) => (T)Bind(typeof(T), name);

        private object Bind(ParameterDescriptor parameter, ModelMetadata metadata)
        {
            var binder = Service<IModelBinderFactory>().CreateBinder(new ModelBinderFactoryContext { BindingInfo = parameter.BindingInfo, Metadata = metadata, CacheToken = parameter });
            return Service<ParameterBinder>().BindModelAsync(_context, binder, _values, parameter, metadata, null).GetAwaiter().GetResult().Model;
        }

        private static T Service<T>() => TestSite.Services.GetRequiredService<T>();

        private static QueryString ToQuery(NameValueCollection query) => query == null ? default : QueryString.Create(Pairs(query));

        private static IEnumerable<KeyValuePair<string, string>> Pairs(NameValueCollection fields)
            => fields.AllKeys.SelectMany(key => fields.GetValues(key).Select(value => new KeyValuePair<string, string>(key, value)));

        /// <summary>與瀏覽器相同，欄位名稱與檔名直接以 UTF-8 送出。</summary>
        private static byte[] Multipart(NameValueCollection form, FakeFile[] files)
        {
            var body = new StringBuilder();
            foreach (var field in Pairs(form))
                body.Append($"--{Boundary}\r\nContent-Disposition: form-data; name=\"{field.Key}\"\r\n\r\n{field.Value}\r\n");
            foreach (var file in files)
                body.Append($"--{Boundary}\r\nContent-Disposition: form-data; name=\"{file.Key}\"; filename=\"{file.FileName}\"\r\nContent-Type: application/octet-stream\r\n\r\n{file.Content}\r\n");
            return Encoding.UTF8.GetBytes(body.Append($"--{Boundary}--\r\n").ToString());
        }
    }
}
