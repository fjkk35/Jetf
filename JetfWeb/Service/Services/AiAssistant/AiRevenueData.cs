using System;
using System.Collections.Generic;

namespace Service.Services.AiAssistant
{
    /// <summary>
    /// 「營收」選單（營收報表、營收報表-到港日、營收總表及明細表）使用的資料。
    /// AI 助手不可查詢這些資料表的內容、結構，也不可讀取相關預存程序的原始碼。
    /// </summary>
    public static class AiRevenueData
    {
        /// <summary>
        /// 拒絕查詢營收資料時回給 AI 的訊息。
        /// </summary>
        public const string RejectMessage = "營收資料不開放 AI 助手查詢，請使用者到「營收」選單查看。";

        /// <summary>
        /// 名稱含這個字的 jetf 物件視為營收資料，例如營收彙總 Income_Report、營收報表預存程序 SP_Select_Income_Details。
        /// </summary>
        private const string RevenueNameKeyword = "Income";

        /// <summary>
        /// 名稱不含 Income、但屬於營收的 jetf 資料表。
        /// </summary>
        private static readonly HashSet<string> RevenueTables = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            // 客戶單價：營收報表計算關稅與到付款營收的單價。
            "customer_price"
        };

        /// <summary>
        /// 判斷資料表、檢視或程式物件是否屬於營收資料。
        /// </summary>
        /// <param name="databaseName">資料庫名稱；空白視為 jetf。</param>
        /// <param name="objectName">物件名稱。</param>
        public static bool IsRevenueObject(string databaseName, string objectName)
        {
            if (string.IsNullOrWhiteSpace(objectName))
            {
                return false;
            }

            var database = string.IsNullOrWhiteSpace(databaseName) ? "jetf" : databaseName.Trim();
            if (!string.Equals(database, "jetf", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            var name = objectName.Trim();
            return name.IndexOf(RevenueNameKeyword, StringComparison.OrdinalIgnoreCase) >= 0 || RevenueTables.Contains(name);
        }

        /// <summary>
        /// 判斷檢視、預存程序或函式的原始碼是否用到營收資料，避免透過其他名稱的物件讀到營收計算方式。
        /// </summary>
        /// <param name="definition">程式物件原始碼。</param>
        public static bool ReferencesRevenueData(string definition)
        {
            if (string.IsNullOrEmpty(definition))
            {
                return false;
            }

            if (definition.IndexOf(RevenueNameKeyword, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }

            foreach (var table in RevenueTables)
            {
                if (definition.IndexOf(table, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
