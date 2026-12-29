using Service.EnumTax;
using Service.Services.AiAssistant;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Service.Services.SystemLog
{
    /// <summary>整理畫面送出的參數：寫入時限制大小，提供給 AI 時不含姓名、電話、地址與證號。</summary>
    public static class SystemLogParameters
    {
        /// <summary>提供給 AI 時，代替個資的內容。</summary>
        public const string HiddenText = "（有填寫，內容不提供）";

        private const string CountKey = "筆數";
        private const string PreviewKey = "前幾筆";
        private const int MaxItems = 5;
        private const int MaxTextLength = 200;
        private const int MaxTotalLength = 4000;

        /// <summary>
        /// 內容是姓名、電話、地址、證號的參數。資料表也有的個資欄位（例如 Recipient、ImporterPhone）列在 AiPersonalData，這裡只補畫面參數才有的名稱。
        /// </summary>
        private static readonly HashSet<string> PersonalNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "IdNo", "TelNo", "phoneOrId", "UserName" };

        /// <summary>內容是不是個資，要看同一次操作的另一個參數：Values 列出屬於個資的選項。</summary>
        private static readonly Dictionary<string, (string Name, string[] Values)> PersonalWhen = new Dictionary<string, (string Name, string[] Values)>(StringComparer.OrdinalIgnoreCase)
        {
            // 貨況查詢V2：以手機查詢。
            ["SearchValue"] = ("SearchType", new[] { "phone" }),
            // 海快後段報關系統：修改申報人、統一編號、聯繫人資料。
            ["newValue"] = ("field", new[] { nameof(SeaClearanceEditField.Importer), nameof(SeaClearanceEditField.Importer_Id), nameof(SeaClearanceEditField.ContactChangeData) })
        };

        /// <summary>轉成寫入紀錄檔的格式。清單只留前幾筆與總數，過長的文字截斷。</summary>
        /// <param name="values">已遮蔽密碼的參數，內容為簡單型別、字典或清單。</param>
        public static JsonObject Build(IDictionary<string, object> values)
        {
            if (values == null || values.Count == 0) return null;

            var result = (JsonObject)ToNode(values);
            return result.ToJsonString().Length <= MaxTotalLength
                ? result
                : new JsonObject { ["欄位過多"] = string.Join("、", values.Keys) };
        }

        /// <summary>轉成提供給 AI 的文字，代號附上畫面上的名稱；hidden 表示有個資沒有提供。</summary>
        /// <param name="parameters">紀錄中的參數。</param>
        /// <param name="path">紀錄的路徑，同名欄位在不同功能的意思可能不同。</param>
        /// <param name="hidden">是否有個資沒有提供。</param>
        public static string DescribeForAi(JsonObject parameters, string path, out bool hidden)
        {
            var parts = new List<string>();
            var hasHidden = false;
            var leaves = Leaves(parameters).ToList();
            foreach (var (name, value) in leaves)
            {
                if (SystemLogValueNames.Find(path, name, value.ToString()) is string text)
                {
                    parts.Add($"{name}={value}（{text}）");
                }
                else if (!IsPersonal(name, value, leaves))
                {
                    parts.Add($"{name}={value}");
                }
                else
                {
                    hasHidden = true;
                    parts.Add($"{name}={HiddenText}");
                }
            }

            hidden = hasHidden;
            return string.Join("; ", parts.Distinct());
        }

        /// <summary>轉成顯示給使用者的完整文字，固定選項顯示畫面上的名稱。</summary>
        public static string Describe(JsonObject parameters, string path)
            => string.Join("; ", Leaves(parameters).Select(item => $"{item.Name}={SystemLogValueNames.Find(path, item.Name, item.Value.ToString()) ?? item.Value.ToString()}"));

        /// <summary>參數中需要到資料庫查名稱的代號，說明各自的資料表。</summary>
        public static IEnumerable<string> FindLookups(JsonObject parameters, string path)
            => Leaves(parameters).Select(item => SystemLogValueNames.FindLookup(path, item.Name)).Where(text => text != null);

        /// <summary>依名稱判斷參數的內容是否可能是個資。</summary>
        public static bool IsPersonal(string name) => name != null && (PersonalNames.Contains(name) || PersonalWhen.ContainsKey(name) || AiPersonalData.IsPersonalColumn(name));

        private static bool IsPersonal(string name, JsonValue value, List<(string Name, JsonValue Value)> leaves)
        {
            // 勾選欄位與已遮蔽的內容沒有個資。
            if (!IsPersonal(name) || value.GetValueKind() is JsonValueKind.True or JsonValueKind.False || value.ToString() == LogMasking.Secret) return false;
            if (!PersonalWhen.TryGetValue(name, out var condition)) return true;

            // 數字是金額，例如入庫紀錄修改金額的 NewValue。
            if (value.GetValueKind() == JsonValueKind.Number) return false;

            // 找不到要對照的參數時無法判斷，當作個資。
            var options = leaves.Where(item => string.Equals(item.Name, condition.Name, StringComparison.OrdinalIgnoreCase)).Select(item => item.Value.ToString()).ToList();
            return options.Count == 0 || options.Any(option => condition.Values.Contains(option, StringComparer.OrdinalIgnoreCase));
        }

        /// <summary>展開成「欄位名稱、值」，巢狀物件與清單使用最內層的欄位名稱；空白的欄位略過。</summary>
        private static IEnumerable<(string Name, JsonValue Value)> Leaves(JsonNode node, string name = null)
        {
            switch (node)
            {
                case JsonObject model:
                    // 過長的清單存成總數與前幾筆，仍使用清單本身的名稱判斷。
                    return model.SelectMany(property => Leaves(property.Value, property.Key == PreviewKey ? name : property.Key == CountKey ? $"{name}{CountKey}" : property.Key));
                case JsonArray items:
                    return items.SelectMany(item => Leaves(item, name));
                case JsonValue value when !string.IsNullOrWhiteSpace(value.ToString()):
                    return new[] { (name, value) };
                default:
                    return Enumerable.Empty<(string, JsonValue)>();
            }
        }

        private static JsonNode ToNode(object value)
        {
            switch (value)
            {
                case null:
                    return null;
                case string text:
                    return text.Length <= MaxTextLength ? text : $"{text.Substring(0, MaxTextLength)}…（共 {text.Length} 字）";
                case bool flag:
                    return flag;
                case DateTime time:
                    return time.ToString(time.TimeOfDay == TimeSpan.Zero ? "yyyy-MM-dd" : "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
                case sbyte or byte or short or ushort or int or uint or long:
                    return Convert.ToInt64(value, CultureInfo.InvariantCulture);
                case decimal number:
                    return number;
                case IDictionary<string, object> model:
                    var result = new JsonObject();
                    foreach (var item in model)
                    {
                        if (item.Value != null) result[item.Key] = ToNode(item.Value);
                    }

                    return result;
                case IEnumerable items:
                    var all = items.Cast<object>().ToList();
                    var array = new JsonArray(all.Take(MaxItems).Select(ToNode).ToArray());
                    return all.Count <= MaxItems ? array : new JsonObject { [CountKey] = all.Count, [PreviewKey] = array };
                default:
                    return ToNode(Convert.ToString(value, CultureInfo.InvariantCulture));
            }
        }
    }
}
