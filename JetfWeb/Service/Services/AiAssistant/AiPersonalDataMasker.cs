using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Service.Services.AiAssistant
{
    /// <summary>
    /// 把文字中的手機、電話、身分證字號換成代號（例如 [手機1]）再送給 AI，
    /// 執行 SQL 時再把代號換回實際值，回答顯示給使用者前也換回原文。每次提問建立一個。
    /// 姓名、地址無法可靠辨識，不在遮罩範圍內；Email 依公司認定不屬於個資，不遮罩。
    /// </summary>
    public sealed class AiPersonalDataMasker
    {
        /// <summary>
        /// 辨識規則：代號名稱、比對樣式、轉成 SQL 實際值的方式。依序套用。
        /// </summary>
        private static readonly IReadOnlyList<(string Label, Regex Pattern, Func<string, string> Normalize)> Rules = new[]
        {
            ("身分證", new Regex(@"(?<![A-Za-z0-9])[A-Za-z][12A-Da-d89]\d{8}(?!\d)", RegexOptions.Compiled), (Func<string, string>)(value => value.ToUpperInvariant())),
            ("手機", new Regex(@"(?<!\d)09\d{2}[- ]?\d{3}[- ]?\d{3}(?!\d)", RegexOptions.Compiled), DigitsOnly),
            ("電話", new Regex(@"(?<!\d)(\(0\d{1,2}\)\s?|0\d{1,2}-)\d{3,4}-?\d{4}(?!\d)", RegexOptions.Compiled), DigitsOnly)
        };

        private static readonly Regex TokenPattern = new Regex(@"\[(身分證|手機|電話)\d+\]", RegexOptions.Compiled);

        /// <summary>
        /// 「代號名稱 + 實際值」對應到代號，讓同一個值在同一次提問中使用相同代號。
        /// </summary>
        private readonly Dictionary<string, string> _tokenByKey = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>
        /// 代號對應到使用者輸入的原文與 SQL 實際值。
        /// </summary>
        private readonly Dictionary<string, (string Original, string SqlValue)> _valueByToken =
            new Dictionary<string, (string Original, string SqlValue)>(StringComparer.Ordinal);

        private readonly Dictionary<string, int> _counters = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly object _lock = new object();

        /// <summary>
        /// 把文字中的個資換成代號。同一個值在同一次提問中一律使用相同代號。
        /// </summary>
        public string Mask(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return text;
            }

            lock (_lock)
            {
                foreach (var rule in Rules)
                {
                    text = rule.Pattern.Replace(text, match => GetToken(rule.Label, match.Value, rule.Normalize(match.Value)));
                }

                return text;
            }
        }

        /// <summary>
        /// 把代號換回使用者輸入的原文，用於顯示給使用者的內容。
        /// </summary>
        public string Unmask(string text)
        {
            return Replace(text, value => value.Original);
        }

        /// <summary>
        /// 把 SQL 中的代號換成實際值。手機與電話換成只含數字的號碼。
        /// </summary>
        public string ResolveForSql(string sql)
        {
            // SQL 字串常值中的單引號要重複，避免值本身破壞語法。
            return Replace(sql, value => value.SqlValue.Replace("'", "''"));
        }

        private string Replace(string text, Func<(string Original, string SqlValue), string> selector)
        {
            if (string.IsNullOrEmpty(text))
            {
                return text;
            }

            lock (_lock)
            {
                return TokenPattern.Replace(text, match => _valueByToken.TryGetValue(match.Value, out var value) ? selector(value) : match.Value);
            }
        }

        private string GetToken(string label, string original, string sqlValue)
        {
            var key = $"{label}\t{sqlValue}";
            if (_tokenByKey.TryGetValue(key, out var existing))
            {
                return existing;
            }

            _counters.TryGetValue(label, out var count);
            count++;
            _counters[label] = count;

            var token = $"[{label}{count}]";
            _tokenByKey[key] = token;
            _valueByToken[token] = (original, sqlValue);
            return token;
        }

        private static string DigitsOnly(string value)
        {
            return new string(value.Where(char.IsDigit).ToArray());
        }
    }
}
