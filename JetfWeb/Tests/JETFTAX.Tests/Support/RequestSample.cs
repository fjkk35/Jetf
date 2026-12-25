using Newtonsoft.Json.Linq;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Web;

namespace JETFTAX.Tests.Support
{
    /// <summary>依 Action 的參數型別產生範例資料，並檢查繫結後的內容是否相同。</summary>
    internal static class RequestSample
    {
        private const int MaxDepth = 4;

        /// <summary>參數中有上傳檔案。</summary>
        public static bool HasFile(MethodInfo action) => action.GetParameters().Any(parameter => IsFile(parameter.ParameterType));

        /// <summary>以參數名稱為欄位的範例；上傳檔案以檔名表示。</summary>
        public static JObject Create(MethodInfo action)
            => new JObject(action.GetParameters().Select(parameter => new JProperty(parameter.Name, Create(parameter.ParameterType, parameter.Name, 0))));

        /// <summary>Model 的內容直接放在最上層，與畫面實際送出的格式相同。</summary>
        public static JObject Flatten(JObject sample)
            => new JObject(sample.Properties().SelectMany(property => property.Value is JObject model ? model.Properties() : new[] { property }));

        /// <summary>將範例分成表單欄位與上傳檔案。</summary>
        public static JObject SplitFiles(MethodInfo action, JObject sample, out FakeFile[] files)
        {
            var names = action.GetParameters().Where(parameter => IsFile(parameter.ParameterType)).Select(parameter => parameter.Name).ToList();
            files = names.SelectMany(name => (sample[name] as JArray ?? new JArray(sample[name])).Select(file => new FakeFile(name, (string)file))).ToArray();
            return new JObject(sample.Properties().Where(property => !names.Contains(property.Name)));
        }

        /// <summary>移除網址參數無法表示的巢狀物件及物件清單。</summary>
        public static JObject WithoutNested(JObject sample)
            => new JObject(sample.Properties().Select(property => property.Value is JObject model ? new JProperty(property.Name, ValuesOnly(model)) : property)
                .Where(property => property.Value is JObject || IsFlat(property)));

        /// <summary>轉成表單欄位；jQuery 使用 Items[0][Name]、Ids[]，FormData 與網址參數使用 Items[0].Name、重複的 Ids。</summary>
        public static NameValueCollection ToFields(JObject content, bool jquery)
        {
            var fields = new NameValueCollection();
            foreach (var property in content.Properties()) AddFields(fields, property.Name, property.Value, jquery);
            return fields;
        }

        /// <summary>列出與範例不同的欄位。</summary>
        public static IEnumerable<string> Differences(JObject sample, IDictionary<string, object> values)
            => sample.Properties().SelectMany(property => Compare(property.Value, values[property.Name], property.Name));

        private static void AddFields(NameValueCollection fields, string name, JToken value, bool jquery)
        {
            if (value is JObject model)
            {
                foreach (var property in model.Properties()) AddFields(fields, jquery ? $"{name}[{property.Name}]" : $"{name}.{property.Name}", property.Value, jquery);
            }
            else if (value is JArray items)
            {
                for (var index = 0; index < items.Count; index++)
                    AddFields(fields, items[index] is JObject ? $"{name}[{index}]" : jquery ? $"{name}[]" : name, items[index], jquery);
            }
            else
            {
                var content = ((JValue)value).Value;
                fields.Add(name, content is bool flag ? (flag ? "true" : "false") : Text(content));
            }
        }

        private static JObject ValuesOnly(JObject model) => new JObject(model.Properties().Where(IsFlat));

        private static bool IsFlat(JProperty property) => property.Value is JValue || property.Value is JArray items && items.All(item => item is JValue);

        private static JToken Create(Type type, string name, int depth)
        {
            var target = Nullable.GetUnderlyingType(type) ?? type;
            if (typeof(HttpPostedFileBase).IsAssignableFrom(target)) return $"{name}.xlsx";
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
            if (value is HttpPostedFileBase file) return file.FileName;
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
