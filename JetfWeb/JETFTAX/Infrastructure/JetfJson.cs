using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Web;

namespace JETFTAX.Infrastructure
{
    /// <summary>
    /// 全站與前端交換的 JSON 格式，沿用升級前 JavaScriptSerializer 的規則：
    /// 欄位名稱與程式相同、日期為 \/Date(毫秒)\/、列舉為數字。前端程式依賴這個格式，不可改用內建的 JSON 設定。
    /// </summary>
    internal static class JetfJson
    {
        private const int MaxDepth = 100;
        private static readonly long EpochTicks = DateTime.UnixEpoch.Ticks;
        private static readonly ConcurrentDictionary<Type, MemberInfo[]> Members = new ConcurrentDictionary<Type, MemberInfo[]>();

        /// <summary>轉成 JSON 文字。</summary>
        public static string Serialize(object value)
        {
            var json = new StringBuilder();
            Write(json, value, 0, new HashSet<object>(ReferenceEqualityComparer.Instance));
            return json.ToString();
        }

        /// <summary>解析成字典、清單與基本型別。整數與小數保留原本的精確度。</summary>
        public static object Deserialize(string json)
        {
            try
            {
                using var document = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = MaxDepth });
                return Read(document.RootElement);
            }
            catch (JsonException ex)
            {
                throw new ArgumentException($"JSON 格式錯誤：{ex.Message}", nameof(json), ex);
            }
        }

        private static object Read(JsonElement element)
        {
            switch (element.ValueKind)
            {
                case JsonValueKind.Object:
                    var properties = new Dictionary<string, object>();
                    foreach (var property in element.EnumerateObject()) properties[property.Name] = Read(property.Value);
                    return properties;
                case JsonValueKind.Array:
                    return element.EnumerateArray().Select(Read).ToList();
                case JsonValueKind.String:
                    return element.GetString();
                case JsonValueKind.Number:
                    return ReadNumber(element.GetRawText());
                case JsonValueKind.True:
                    return true;
                case JsonValueKind.False:
                    return false;
                default:
                    return null;
            }
        }

        private static object ReadNumber(string text)
        {
            if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var integer)) return integer;
            if (long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number)) return number;
            if (decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var money)) return money;
            return double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
        }

        private static void Write(StringBuilder json, object value, int depth, HashSet<object> parents)
        {
            if (++depth > MaxDepth) throw new ArgumentException("超過 JSON 允許的層數。");

            switch (value)
            {
                case null:
                case DBNull _:
                case '\0':
                    json.Append("null");
                    return;
                case string text:
                    WriteText(json, text);
                    return;
                case char character:
                    WriteText(json, character.ToString());
                    return;
                case bool flag:
                    json.Append(flag ? "true" : "false");
                    return;
                case DateTime time:
                    WriteTime(json, time.ToUniversalTime());
                    return;
                case DateTimeOffset time:
                    WriteTime(json, time.UtcDateTime);
                    return;
                case Guid id:
                    json.Append('"').Append(id).Append('"');
                    return;
                case Uri uri:
                    WriteText(json, uri.GetComponents(UriComponents.SerializationInfoString, UriFormat.UriEscaped));
                    return;
                case Enum option:
                    json.Append(option.ToString("D"));
                    return;
                case double number:
                    json.Append(number.ToString("r", CultureInfo.InvariantCulture));
                    return;
                case float number:
                    json.Append(number.ToString("r", CultureInfo.InvariantCulture));
                    return;
            }

            if (value is decimal || value.GetType().IsPrimitive)
            {
                json.Append(Convert.ToString(value, CultureInfo.InvariantCulture));
                return;
            }

            if (!parents.Add(value)) throw new InvalidOperationException($"{value.GetType()} 的內容循環參考，無法轉成 JSON。");
            if (value is IDictionary dictionary) WriteDictionary(json, dictionary, depth, parents);
            else if (value is IEnumerable items) WriteItems(json, items, depth, parents);
            else WriteObject(json, value, depth, parents);
            parents.Remove(value);
        }

        private static void WriteDictionary(StringBuilder json, IDictionary dictionary, int depth, HashSet<object> parents)
        {
            json.Append('{');
            var first = true;
            foreach (DictionaryEntry entry in dictionary)
            {
                if (!(entry.Key is string name)) throw new ArgumentException($"{dictionary.GetType()} 的索引不是文字，無法轉成 JSON。");
                WriteName(json, name, ref first);
                Write(json, entry.Value, depth, parents);
            }

            json.Append('}');
        }

        private static void WriteItems(StringBuilder json, IEnumerable items, int depth, HashSet<object> parents)
        {
            json.Append('[');
            var first = true;
            foreach (var item in items)
            {
                if (!first) json.Append(',');
                first = false;
                Write(json, item, depth, parents);
            }

            json.Append(']');
        }

        private static void WriteObject(StringBuilder json, object value, int depth, HashSet<object> parents)
        {
            json.Append('{');
            var first = true;
            foreach (var member in Members.GetOrAdd(value.GetType(), GetMembers))
            {
                WriteName(json, member.Name, ref first);
                Write(json, member is FieldInfo field ? field.GetValue(value) : ((PropertyInfo)member).GetValue(value), depth, parents);
            }

            json.Append('}');
        }

        private static MemberInfo[] GetMembers(Type type)
            => type.GetFields(BindingFlags.Instance | BindingFlags.Public).Cast<MemberInfo>()
                .Concat(type.GetProperties(BindingFlags.Instance | BindingFlags.Public)
                    .Where(property => property.GetGetMethod() != null && property.GetIndexParameters().Length == 0))
                .ToArray();

        private static void WriteName(StringBuilder json, string name, ref bool first)
        {
            if (!first) json.Append(',');
            first = false;
            WriteText(json, name);
            json.Append(':');
        }

        private static void WriteText(StringBuilder json, string text)
            => json.Append('"').Append(HttpUtility.JavaScriptStringEncode(text)).Append('"');

        private static void WriteTime(StringBuilder json, DateTime utc)
            => json.Append("\"\\/Date(").Append((utc.Ticks - EpochTicks) / TimeSpan.TicksPerMillisecond).Append(")\\/\"");
    }
}
