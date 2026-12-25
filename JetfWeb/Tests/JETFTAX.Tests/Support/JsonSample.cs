using Newtonsoft.Json.Linq;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Web;
using System.Web.Mvc;

namespace JETFTAX.Tests.Support
{
    /// <summary>依 Action 的參數型別產生範例 JSON，並檢查繫結後的內容是否相同。</summary>
    internal static class JsonSample
    {
        private const int MaxDepth = 4;

        /// <summary>有參數、不限 GET，且不是上傳檔案的 Action。</summary>
        public static bool CanReceive(MethodInfo action)
        {
            var parameters = action.GetParameters();
            return parameters.Length > 0 && !action.IsDefined(typeof(HttpGetAttribute)) &&
                   !parameters.Any(parameter => IsFile(parameter.ParameterType));
        }

        /// <summary>以參數名稱為欄位的 JSON；只有一個 Model 時，也產生直接送出 Model 內容的 JSON。</summary>
        public static IEnumerable<JObject> Requests(MethodInfo action)
        {
            var parameters = action.GetParameters();
            yield return new JObject(parameters.Select(parameter => new JProperty(parameter.Name, Create(parameter.ParameterType, parameter.Name, 0))));
            if (parameters.Length == 1 && Create(parameters[0].ParameterType, parameters[0].Name, 0) is JObject model) yield return model;
        }

        /// <summary>列出與範例不同的欄位。</summary>
        public static IEnumerable<string> Differences(MethodInfo action, IDictionary<string, object> values)
            => action.GetParameters().SelectMany(parameter =>
                Compare(Create(parameter.ParameterType, parameter.Name, 0), values[parameter.Name], parameter.Name));

        private static JToken Create(Type type, string name, int depth)
        {
            var target = Nullable.GetUnderlyingType(type) ?? type;
            // 每個欄位使用不同的值，才能發現欄位對錯。
            var number = name.Aggregate(7, (sum, character) => (sum * 31 + character) % 9973) + 1;
            if (target == typeof(string) || target == typeof(object)) return $"{name} 測試";
            if (target == typeof(bool)) return true;
            if (target == typeof(DateTime)) return new DateTime(2026, 1, 1).AddMinutes(number).ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);
            if (target.IsEnum) return Convert.ToInt64(Enum.GetValues(target).Cast<object>().Last(), CultureInfo.InvariantCulture);
            if (target == typeof(decimal)) return number + 0.25m;
            if (target == typeof(double) || target == typeof(float)) return number + 0.5;
            if (target == typeof(byte)) return number % 256;
            if (target.IsPrimitive) return number;
            if (ElementType(target) is Type element) return new JArray(Create(element, $"{name}1", depth + 1), Create(element, $"{name}2", depth + 1));
            if (typeof(IEnumerable).IsAssignableFrom(target) || target.IsAbstract) throw new NotSupportedException($"{name} 的型別 {target} 需要補上範例。");

            return new JObject(target.GetProperties()
                .Where(property => property.GetSetMethod() != null && property.GetIndexParameters().Length == 0 &&
                                   !IsFile(property.PropertyType) &&
                                   (depth < MaxDepth || IsValue(property.PropertyType)))
                .Select(property => new JProperty(property.Name, Create(property.PropertyType, property.Name, depth + 1))));
        }

        private static IEnumerable<string> Compare(JToken expected, object actual, string path)
        {
            if (actual == null) return new[] { $"{path} 沒有收到內容" };
            if (expected is JObject model)
                return model.Properties().SelectMany(property => Compare(property.Value, actual.GetType().GetProperty(property.Name).GetValue(actual), $"{path}.{property.Name}"));
            if (expected is JArray items)
            {
                var received = ((IEnumerable)actual).Cast<object>().ToList();
                return received.Count != items.Count
                    ? new[] { $"{path} 應有 {items.Count} 筆，收到 {received.Count} 筆" }
                    : items.SelectMany((item, index) => Compare(item, received[index], $"{path}[{index}]"));
            }

            var text = Text(actual);
            return text == Text(((JValue)expected).Value) ? Enumerable.Empty<string>() : new[] { $"{path} 應為 {expected}，收到 {text}" };
        }

        private static string Text(object value)
        {
            if (value is DateTime date) return date.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);
            if (value is Enum) value = Convert.ToInt64(value, CultureInfo.InvariantCulture);
            return Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        private static bool IsFile(Type type) => typeof(HttpPostedFileBase).IsAssignableFrom(ElementType(type) ?? type);

        private static bool IsValue(Type type)
        {
            var target = Nullable.GetUnderlyingType(type) ?? type;
            return target.IsPrimitive || target.IsEnum || target == typeof(string) || target == typeof(decimal) || target == typeof(DateTime);
        }

        private static Type ElementType(Type type)
        {
            if (type.IsArray) return type.GetElementType();
            return type.IsGenericType && type.GetGenericArguments().Length == 1 && typeof(IEnumerable).IsAssignableFrom(type)
                ? type.GetGenericArguments()[0]
                : null;
        }
    }
}
