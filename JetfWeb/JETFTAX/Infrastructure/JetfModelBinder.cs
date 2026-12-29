using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

namespace JETFTAX.Infrastructure
{
    /// <summary>全部 Action 參數改用 <see cref="JetfModelBinder"/>。</summary>
    internal sealed class JetfModelBinderProvider : IModelBinderProvider
    {
        private static readonly JetfModelBinder Binder = new JetfModelBinder();

        public IModelBinder GetBinder(ModelBinderProviderContext context)
        {
            var source = context.BindingInfo.BindingSource;
            var isRequestValue = source == null || source == BindingSource.ModelBinding || source == BindingSource.Form ||
                                 source == BindingSource.Query || source == BindingSource.Path || source == BindingSource.FormFile;
            return isRequestValue && context.Metadata.ModelType != typeof(CancellationToken) ? Binder : null;
        }
    }

    /// <summary>
    /// 將 JSON、表單、網址參數與上傳檔案轉成 Action 參數，沿用升級前 MVC 5 的轉換規則。
    /// 內建的繫結會把留空的文字參數變成 null，JSON 也只能對應一個標示 [FromBody] 的參數，因此不使用。
    /// 規則記錄在 JsonBindingTests 與 FormBindingTests。
    /// </summary>
    internal sealed class JetfModelBinder : IModelBinder
    {
        private static readonly ConcurrentDictionary<Type, PropertyInfo[]> Properties = new ConcurrentDictionary<Type, PropertyInfo[]>();

        public Task BindModelAsync(ModelBindingContext context)
        {
            var state = new BindingState(context);
            var name = context.ModelName;
            var model = name.Length == 0 || state.ContainsPrefix(name) || IsFile(context.ModelType)
                ? Bind(state, context.ModelType, name.Length == 0 && IsFile(context.ModelType) ? context.FieldName : name, name, null)
                : null;

            if (model != null)
            {
                context.Result = ModelBindingResult.Success(model);
                return Task.CompletedTask;
            }

            if (context.ModelState.GetFieldValidationState(name) == ModelValidationState.Unvalidated && context.ModelState.ContainsKey(name))
                context.ModelState.MarkFieldValid(name);
            EnsureOptional(context);
            return Task.CompletedTask;
        }

        /// <summary>沒有收到必要的數字或日期參數時停止執行，不可當成 0 繼續處理。</summary>
        private static void EnsureOptional(ModelBindingContext context)
        {
            if (AllowsNull(context.ModelType)) return;

            var parameter = context.ActionContext.ActionDescriptor?.Parameters.OfType<ControllerParameterDescriptor>()
                .FirstOrDefault(item => item.Name == context.FieldName)?.ParameterInfo;
            if (parameter != null && !parameter.HasDefaultValue)
                throw new ArgumentException($"缺少必要參數 {context.FieldName}，或內容格式不正確。", context.FieldName);
        }

        private static object Bind(BindingState state, Type type, string name, string displayName, object existing)
        {
            if (IsFile(type)) return state.GetFiles(type, name);
            if (name.Length > 0 && state.TryGetValue(name, out var value, out var culture))
            {
                state.ModelState.SetModelValue(name, value is string[] texts ? texts : value, AttemptedText(value));
                return BindValue(state, type, name, displayName, value, culture);
            }

            return IsComplex(type) ? BindComplex(state, type, name, existing) : null;
        }

        private static object BindValue(BindingState state, Type type, string name, string displayName, object value, CultureInfo culture)
        {
            if (type.IsInstanceOfType(value)) return value;

            var element = type == typeof(string) || type.IsArray ? null : ElementType(type);
            if (element == null) return Convert(state, name, displayName, value, type, culture);

            var list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(element));
            if (Convert(state, name, displayName, value, element.MakeArrayType(), culture) is Array items)
            {
                foreach (var item in items) list.Add(item);
            }

            return list;
        }

        private static object BindComplex(BindingState state, Type type, string name, object existing)
        {
            var element = ElementType(type);
            if (element != null) return BindList(state, type, element, name);

            var model = existing ?? Activator.CreateInstance(type);
            foreach (var property in Properties.GetOrAdd(type, GetProperties)) BindProperty(state, model, property, name);
            return model;
        }

        private static object BindList(BindingState state, Type type, Type element, string name)
        {
            var list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(element));
            for (var index = 0; ; index++)
            {
                var itemName = $"{name}[{index}]";
                if (!state.ContainsPrefix(itemName)) break;

                var item = Bind(state, element, itemName, itemName, null);
                if (item == null && !AllowsNull(element))
                {
                    state.AddError(itemName, "必須有值。");
                    item = Activator.CreateInstance(element);
                }

                list.Add(item);
            }

            if (list.Count == 0) return null;
            if (!type.IsArray) return list;

            var array = Array.CreateInstance(element, list.Count);
            list.CopyTo(array, 0);
            return array;
        }

        private static void BindProperty(BindingState state, object model, PropertyInfo property, string prefix)
        {
            var name = prefix.Length == 0 ? property.Name : $"{prefix}.{property.Name}";
            if (!state.ContainsPrefix(name)) return;

            var displayName = state.DisplayName(property);
            var value = Bind(state, property.PropertyType, name, displayName, IsComplex(property.PropertyType) ? property.GetValue(model) : null);
            if (value is string text && text.Length == 0) value = null;
            if (value == null && !AllowsNull(property.PropertyType))
            {
                var required = property.GetCustomAttribute<RequiredAttribute>();
                state.AddError(name, required?.FormatErrorMessage(displayName) ?? "必須有值。");
                return;
            }

            if (property.GetSetMethod() == null) return;
            try
            {
                property.SetValue(model, value);
            }
            catch (TargetInvocationException ex)
            {
                state.AddError(name, ex.InnerException?.Message ?? ex.Message);
            }
        }

        private static object Convert(BindingState state, string name, string displayName, object value, Type type, CultureInfo culture)
        {
            try
            {
                return ConvertTo(value, type, culture);
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException || ex is FormatException || ex is OverflowException || ex is NotSupportedException || ex is InvalidCastException)
            {
                state.AddError(name, $"值 '{AttemptedText(value)}' 無效。");
                return null;
            }
        }

        private static object ConvertTo(object value, Type type, CultureInfo culture)
        {
            if (value == null || type.IsInstanceOfType(value)) return value;

            var values = value as string[];
            if (!type.IsArray) return values == null ? ConvertSimple(value, type, culture) : values.Length == 0 ? null : ConvertSimple(values[0], type, culture);

            var element = type.GetElementType();
            var array = Array.CreateInstance(element, values?.Length ?? 1);
            for (var index = 0; index < array.Length; index++)
                array.SetValue(ConvertSimple(values == null ? value : values[index], element, culture), index);
            return array;
        }

        private static object ConvertSimple(object value, Type type, CultureInfo culture)
        {
            if (value == null || type.IsInstanceOfType(value)) return value;

            var target = Nullable.GetUnderlyingType(type) ?? type;
            if (value is string text)
            {
                if (string.IsNullOrWhiteSpace(text)) return null;
            }
            else if (value is IConvertible convertible)
            {
                try
                {
                    // JSON 數字與布林：3.7 轉整數為 4，true 轉整數為 1。
                    return convertible.ToType(target, culture);
                }
                catch (Exception ex) when (ex is InvalidCastException || ex is FormatException || ex is OverflowException)
                {
                    // 改用型別轉換器，仍無法轉換時由它回報錯誤。
                }
            }

            var converter = TypeDescriptor.GetConverter(target);
            if (converter.CanConvertFrom(value.GetType())) return converter.ConvertFrom(null, culture, value);

            var source = TypeDescriptor.GetConverter(value.GetType());
            if (source.CanConvertTo(target)) return source.ConvertTo(null, culture, value, target);
            if (target.IsEnum && value is int number) return Enum.ToObject(target, number);
            throw new InvalidOperationException($"無法將 {value.GetType()} 轉成 {type}。");
        }

        private static string AttemptedText(object value)
            => value is string[] texts ? string.Join(",", texts) : System.Convert.ToString(value, CultureInfo.InvariantCulture);

        private static PropertyInfo[] GetProperties(Type type)
            => type.GetProperties(BindingFlags.Instance | BindingFlags.Public)
                .Where(property => property.GetGetMethod() != null && property.GetIndexParameters().Length == 0 &&
                                   (property.GetSetMethod() != null || (IsComplex(property.PropertyType) && ElementType(property.PropertyType) == null && !property.PropertyType.IsValueType)))
                .ToArray();

        private static bool AllowsNull(Type type) => !type.IsValueType || Nullable.GetUnderlyingType(type) != null;

        private static bool IsComplex(Type type) => !TypeDescriptor.GetConverter(type).CanConvertFrom(typeof(string));

        private static bool IsFile(Type type) => type == typeof(IFormFile) || type == typeof(IFormFile[]);

        /// <summary>陣列與清單的項目型別；不是清單時為 null。</summary>
        private static Type ElementType(Type type)
        {
            if (type.IsArray) return type.GetElementType();
            if (!typeof(IEnumerable).IsAssignableFrom(type) || type == typeof(string)) return null;

            var element = type.IsGenericType && type.GetGenericArguments().Length == 1 ? type.GetGenericArguments()[0] : null;
            if (element == null || !type.IsAssignableFrom(typeof(List<>).MakeGenericType(element)))
                throw new NotSupportedException($"Action 參數不支援 {type}，清單請使用 List 或陣列。");
            return element;
        }

        /// <summary>單次繫結的資料來源與錯誤紀錄。</summary>
        private sealed class BindingState
        {
            private readonly IList<IValueProvider> _providers;
            private readonly HttpRequest _request;
            private readonly IModelMetadataProvider _metadata;

            public BindingState(ModelBindingContext context)
            {
                _providers = context.ValueProvider as IList<IValueProvider> ?? new[] { context.ValueProvider };
                _request = context.HttpContext.Request;
                _metadata = (IModelMetadataProvider)context.HttpContext.RequestServices.GetService(typeof(IModelMetadataProvider));
                ModelState = context.ModelState;
            }

            public ModelStateDictionary ModelState { get; }

            public bool ContainsPrefix(string prefix) => _providers.Any(provider => provider.ContainsPrefix(prefix));

            /// <summary>依來源順序取得第一個內容。表單與網址參數為文字陣列，JSON 為原本的型別。</summary>
            public bool TryGetValue(string name, out object value, out CultureInfo culture)
            {
                foreach (var provider in _providers)
                {
                    if (provider is JsonValueProvider json)
                    {
                        culture = CultureInfo.CurrentCulture;
                        if (json.TryGetRaw(name, out value)) return true;
                        continue;
                    }

                    var result = provider.GetValue(name);
                    if (result == ValueProviderResult.None) continue;

                    value = result.Values.ToArray();
                    culture = result.Culture;
                    return true;
                }

                value = null;
                culture = null;
                return false;
            }

            /// <summary>沒有選擇檔案時為 null。</summary>
            public object GetFiles(Type type, string name)
            {
                if (!_request.HasFormContentType) return null;

                var files = _request.Form.Files
                    .Where(file => string.Equals(file.Name, name, StringComparison.OrdinalIgnoreCase) && (file.Length > 0 || !string.IsNullOrEmpty(file.FileName)))
                    .ToArray();
                if (files.Length == 0) return null;
                return type.IsArray ? files : files[0];
            }

            public string DisplayName(PropertyInfo property)
                => _metadata.GetMetadataForProperty(property.ReflectedType, property.Name).GetDisplayName();

            /// <summary>每個欄位只記錄第一個錯誤。</summary>
            public void AddError(string name, string message)
            {
                if (ModelState.GetFieldValidationState(name) != ModelValidationState.Invalid) ModelState.TryAddModelError(name, message);
            }
        }
    }
}
