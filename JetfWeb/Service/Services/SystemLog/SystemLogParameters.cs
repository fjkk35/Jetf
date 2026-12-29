using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Service.Services.SystemLog
{
    /// <summary>整理畫面送出的參數：寫入時限制大小，提供給 AI 時只保留確定不是個資的欄位。</summary>
    public static class SystemLogParameters
    {
        /// <summary>提供給 AI 時，代替不在允許清單的內容。</summary>
        public const string HiddenText = "（有填寫，內容不提供）";

        private const string CountKey = "筆數";
        private const string PreviewKey = "前幾筆";
        private const int MaxItems = 5;
        private const int MaxTextLength = 200;
        private const int MaxTotalLength = 4000;

        /// <summary>
        /// 可以提供給 AI 的文字欄位：日期、客戶代號、單號、倉儲、狀態與種類。
        /// 不在清單的文字只告訴 AI「有填寫」，因此新增欄位時不會誤送個資；確定不是個資才加入。
        /// </summary>
        private static readonly HashSet<string> PublicNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            // 日期
            "sDate", "eDate", "Date", "StartDate", "EndDate", "DataDate", "DataDateStart", "DataDateEnd", "startTime", "endTime", "sTime", "eTime",
            "InboundDateStart", "InboundDateEnd", "OutDateStart", "OutDateEnd", "OutboundDateStart", "OutboundDateEnd", "ShipDateStart", "ShipDateEnd",
            "CreatedDateStart", "CreatedDateEnd", "CreatedTimeStart", "CreatedTimeEnd", "ProcessTimeStart", "ProcessTimeEnd",
            "SignOutDateStart", "SignOutDateEnd", "MatchTimieStart", "MatchTimieEnd", "ImportDate", "selectedDate", "PickupTime", "upload_time", "timeBetween",

            // 客戶、倉儲與派件公司
            "CustCode", "CustCodes", "Cust_Code", "CustomerCode", "CustomerCodes", "SelectedCustCodes", "CustId", "CustIds", "custTypeId",
            "CustType", "TransNo", "TransName", "StoreCode", "LocationCode", "NewLocationCode", "PortArea", "Platform",

            // 單號
            "TrackingNo", "TrackingNoList", "NewTrackingNo", "OutboundTrackingNo", "ReturnTrackingNo", "cargoNumber", "DlvInv", "dlv_inv", "DlvInvList",
            "DeliveryNumbers", "MainNumber", "MainNumbers", "MainNumberList", "MawbNo", "HawbNo", "Mwb", "BlNo", "HwbNoList", "HwbqList",
            "bagNumber", "BagNoList", "DeclNo", "OrderNo", "OrderNoList", "JetfSerial", "JetfSerialList",

            // 狀態與種類
            "source", "SourceType", "type", "dataType", "PdtDataType", "TranType", "taxType", "IncludeTax", "ProcessType", "process_type",
            "WarehouseProcessType", "SearchType", "rdoSearchType", "Status", "HctSendStatus", "AuthorizeStatus", "IsSend", "QueryApiType",
            "Supplier", "JobType", "DeclType", "NotificationFlag", "Category", "CategoryName", "StepName", "PartnerId", "Id", "Ids", "SeqNo"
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

        /// <summary>轉成提供給 AI 的文字，代號附上畫面上的名稱；hidden 表示有內容沒有提供。</summary>
        /// <param name="parameters">紀錄中的參數。</param>
        /// <param name="path">紀錄的路徑，同名欄位在不同功能的意思可能不同。</param>
        /// <param name="hidden">是否有內容沒有提供。</param>
        public static string DescribeForAi(JsonObject parameters, string path, out bool hidden)
        {
            var parts = new List<string>();
            var hasHidden = false;
            foreach (var (name, value) in Leaves(parameters))
            {
                // 固定選項的值一定不是個資，不必列在允許清單。
                if (SystemLogValueNames.Find(path, name, value.ToString()) is string text)
                {
                    parts.Add($"{name}={value}（{text}）");
                }
                else if (IsPublic(name, value))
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

        private static bool IsPublic(string name, JsonValue value)
        {
            switch (value.GetValueKind())
            {
                case JsonValueKind.True:
                case JsonValueKind.False:
                    return true;
                case JsonValueKind.Number:
                    // 八位以上的數字可能是電話或統編，仍依名稱判斷。
                    return PublicNames.Contains(name) || value.ToString().Length < 8;
                default:
                    return PublicNames.Contains(name) || value.ToString() == LogMasking.Secret;
            }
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
