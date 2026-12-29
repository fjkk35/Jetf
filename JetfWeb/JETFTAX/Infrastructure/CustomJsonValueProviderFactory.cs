using Microsoft.AspNetCore.Mvc.ModelBinding;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;

namespace JETFTAX.Infrastructure
{
    /// <summary>將 JSON 要求攤平成「Items[0].Name」形式的欄位，讓 JSON、表單與網址參數使用相同的繫結規則。</summary>
    public sealed class CustomJsonValueProviderFactory : IValueProviderFactory
    {
        public async Task CreateValueProviderAsync(ValueProviderFactoryContext context)
        {
            var request = context.ActionContext.HttpContext.Request;
            if (request.ContentType?.StartsWith("application/json", StringComparison.OrdinalIgnoreCase) != true) return;

            using var reader = new StreamReader(request.Body);
            var body = await reader.ReadToEndAsync(context.ActionContext.HttpContext.RequestAborted);
            var content = string.IsNullOrWhiteSpace(body) ? null : JetfJson.Deserialize(body);
            if (content == null) return;

            var values = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            AddToBackingStore(values, string.Empty, content);
            context.ValueProviders.Add(new JsonValueProvider(values));
        }

        private static void AddToBackingStore(Dictionary<string, object> backingStore, string prefix, object value)
        {
            if (value is Dictionary<string, object> properties)
            {
                foreach (var entry in properties)
                    AddToBackingStore(backingStore, string.IsNullOrEmpty(prefix) ? entry.Key : $"{prefix}.{entry.Key}", entry.Value);
            }
            else if (value is List<object> items)
            {
                for (var index = 0; index < items.Count; index++)
                    AddToBackingStore(backingStore, $"{prefix}[{index}]", items[index]);
            }
            else
            {
                backingStore[prefix] = value;
            }
        }
    }

    /// <summary>JSON 欄位。除了文字，也保留數字與布林原本的型別供 <see cref="JetfModelBinder"/> 轉換。</summary>
    internal sealed class JsonValueProvider : IValueProvider
    {
        private readonly Dictionary<string, object> _values;
        private readonly PrefixContainer _prefixes;

        public JsonValueProvider(Dictionary<string, object> values)
        {
            _values = values;
            _prefixes = new PrefixContainer(values.Keys);
        }

        public bool ContainsPrefix(string prefix) => _prefixes.ContainsPrefix(prefix);

        public bool TryGetRaw(string key, out object value) => _values.TryGetValue(key, out value);

        public ValueProviderResult GetValue(string key)
            => TryGetRaw(key, out var value)
                ? new ValueProviderResult(Convert.ToString(value, CultureInfo.InvariantCulture), CultureInfo.InvariantCulture)
                : ValueProviderResult.None;
    }
}
