using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Service.Services.SystemLog
{
    /// <summary>
    /// 把紀錄中的網址路徑換成畫面上的功能名稱，例如 /WorkLoad/SeaBagNoWork 換成「作業量 → 海快錯單作業」。
    /// 名稱取自選單（Scripts/_Layout.js）；不在選單的動作才寫在這裡。
    /// </summary>
    public sealed class SystemPageNames
    {
        private const string DefaultAction = "Index";
        private static readonly Regex GroupPattern = new Regex(@"\btitle:\s*'(?<title>[^']+)'", RegexOptions.Compiled);
        private static readonly Regex PagePattern = new Regex(@"\btext:\s*'(?<text>[^']+)',\s*url:\s*'~/(?<controller>[^'/]+)(/(?<action>[^'/]+))?'", RegexOptions.Compiled);

        private const string SharedOptions = "載入選項或清單（多個功能共用）";

        /// <summary>不屬於單一選單功能的動作，或其他頁面也會呼叫的動作；只寫 Controller 時代表整個 Controller。</summary>
        private static readonly Dictionary<string, string> SharedNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Account/Login"] = "登入",
            ["Account/SsoLogin"] = "SSO 登入",
            ["Account/LogOff"] = "登出",
            ["Captcha"] = "登入驗證碼",
            ["AccessDenied"] = "沒有權限的提示頁",
            ["Home"] = "首頁",
            ["LoginSuccess"] = "首頁",
            ["LineLogin"] = "LINE 綁定",
            ["AiAssistant"] = "AI 助手",
            ["DropDownList"] = SharedOptions,
            ["ApprovalCategory/GetAll"] = SharedOptions,
            ["AuthorizationForm/GetAll"] = SharedOptions,
            ["CustomerTaxSetting/GetCustomerTaxSettings"] = SharedOptions,
            ["CustomsBroker/GetAllForDropdown"] = SharedOptions,
            ["SeaClearanceCustomer/GetSelectedCustomers"] = SharedOptions,
            ["SeaTaxUpload/GetSeaTaxTypeList"] = SharedOptions,
            ["ShipmentInboundRecord/GetCustList"] = SharedOptions,
            ["Step/GetAllSteps"] = SharedOptions,
            ["Download/DownloadFile"] = "下載檔案（多個功能共用）",
            ["Download/DownloadExample"] = "下載範例檔（多個功能共用）",
            ["Cargo/CargoSignReceipt"] = "查看簽收單（多個功能共用）",
            ["ShipmentInboundRecord/HctTracking"] = "查看新竹物流貨態（多個功能共用）",
            ["EtlClearanceDetails/EtlClearanceDetailsExcel"] = "清關作業 → 空快清關明細表 或 空快清關主號明細表",
            ["CCLWork/ScanCargoDetailsExcel"] = "清關作業 → 掃貨上車交接派件公司明細表 或 掃貨上車交接客戶派件公司明細表",
            ["ShipmentInboundReturnImport"] = "貨件導入上傳（未列在選單）"
        };

        /// <summary>名稱看不出屬於哪個頁面，或只由其他頁面呼叫的動作，對應到選單上的頁面。</summary>
        private static readonly Dictionary<string, string> PageOfAction = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["AbnormalState/GetAllAbnormalStates"] = "SeaClearance/Index",
            ["Cargo/DownloadFile"] = "SearchCargo/Index",
            ["Cargo/GetTaxNumberPdf"] = "SearchCargo/Index",
            ["Cargo/ProcessExcel"] = "Cargo/DownloadProcess",
            ["Download/SeaModifyExcel"] = "Download/DownloadSeaModify",
            ["Download/SeaModifyGExcel"] = "Download/DownloadSeaModifyG",
            ["Invoice/InvoiceWork"] = "InvoiceNew/Index",
            ["Invoice/InvoiceWorkExcel"] = "InvoiceNew/Index",
            ["SjlBatchImport/UpdateTransName"] = "SjlBatchImport/Search",
            ["WorkLoad/EtlBagNoExcel"] = "WorkLoad/UploadFileEtlBagNo"
        };

        private readonly Dictionary<string, Dictionary<string, string>> _pages = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> _names = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>建立對照。</summary>
        /// <param name="menuLines">選單檔的內容；每個功能寫在同一行。</param>
        public SystemPageNames(IEnumerable<string> menuLines)
        {
            string group = null;
            foreach (var line in menuLines.Where(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal)))
            {
                var title = GroupPattern.Match(line);
                if (title.Success) group = title.Groups["title"].Value;

                var page = PagePattern.Match(line);
                if (!page.Success) continue;

                var controller = page.Groups["controller"].Value;
                var action = page.Groups["action"].Success ? page.Groups["action"].Value : DefaultAction;
                if (!_pages.TryGetValue(controller, out var actions)) actions = _pages[controller] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                actions[action] = $"{group} → {page.Groups["text"].Value}";
            }
        }

        /// <summary>寫在程式裡、不是從選單讀取的動作。</summary>
        public static IEnumerable<string> ExtraKeys => SharedNames.Keys.Concat(PageOfAction.Keys);

        /// <summary>選單上的頁面數。</summary>
        public int Count => _pages.Values.Sum(actions => actions.Count);

        /// <summary>取得路徑所屬的功能名稱，頁面內的查詢、上傳、下載也算在該功能；對不到時為 null。</summary>
        public string Find(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            if (!_names.TryGetValue(path, out var name)) _names[path] = name = FindCore(path);
            return name;
        }

        private string FindCore(string path)
        {
            var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);

            // 網站可能放在子目錄，第一段不是功能時從第二段開始找。
            return segments.Take(2).Select((controller, index) => FindAction(controller, segments.ElementAtOrDefault(index + 1) ?? DefaultAction)).FirstOrDefault(name => name != null);
        }

        private string FindAction(string controller, string action)
        {
            var key = $"{controller}/{action}";
            if (SharedNames.TryGetValue(key, out var name) || SharedNames.TryGetValue(controller, out name)) return name;

            if (PageOfAction.TryGetValue(key, out var page))
            {
                var parts = page.Split('/');
                (controller, action) = (parts[0], parts[1]);
            }

            if (!_pages.TryGetValue(controller, out var actions)) return null;
            if (actions.Count == 1) return actions.Values.First();

            // 同一個 Controller 有多個頁面時，動作以頁面名稱開頭，例如 SeaBagNoWorkExcel 屬於 SeaBagNoWork。
            var owner = actions.Keys.Where(item => action.StartsWith(item, StringComparison.OrdinalIgnoreCase)).OrderByDescending(item => item.Length).FirstOrDefault();
            return actions.GetValueOrDefault(owner ?? DefaultAction);
        }
    }
}
