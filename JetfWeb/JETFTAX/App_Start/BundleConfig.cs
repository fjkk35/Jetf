using System;
using System.Collections.Generic;

namespace JETFTAX
{
    /// <summary>合併成單一檔案的 JS 與 CSS，頁面以 @Scripts.Render 或 @Styles.Render 載入。</summary>
    internal static class BundleConfig
    {
        /// <summary>來源以網站根目錄為準；結尾為 /* 時包含子資料夾的全部 js。</summary>
        public static readonly IReadOnlyDictionary<string, string[]> Bundles = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["~/bundles/angularDetailCore"] = new[]
            {
                "Scripts/lib/angular/angular.min.js",
                "Scripts/lib/angular/ui-bootstrap-tpls.min.js",
                "Scripts/lib/angular/angular-locale_zh-cn.js",
                "Scripts/lib/moment/moment.min.js",
                "Scripts/lib/moment/zh-tw.min.js",
                "Scripts/common/angular-filters.js",
                "Scripts/common/angular-session.js"
            },
            ["~/bundles/angular"] = new[]
            {
                "Scripts/lib/angular/angular.min.js",
                "Scripts/lib/angular/ui-bootstrap-tpls.min.js",
                "Scripts/lib/angular/angular-locale_zh-cn.js",
                "Scripts/lib/moment/moment.min.js",
                "Scripts/common/angular-filters.js",
                "Scripts/common/angular-session.js",
                "Scripts/_Layout.js",
                "Scripts/ng-controllers/*",
                "Scripts/directives/*"
            },
            ["~/bundles/seaClearanceDetail"] = new[] { "Scripts/ng-controllers/SeaClearance/SeaClearanceDetail.js" },
            // 右下角 AI 助手
            ["~/bundles/aiAssistant"] = new[] { "Scripts/ai-assistant.js" },
            ["~/Content/aiAssistant"] = new[] { "Content/ai-assistant.css" }
        };
    }
}
