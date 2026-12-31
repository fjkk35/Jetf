using System;
using System.Collections.Generic;
using System.Linq;

namespace Service.Services.ShipmentInboundCommon
{
    /// <summary>
    /// 捷利的客戶代號。捷利 API（TaxPortalApi）與捷利倉庫通知（JetfWeb、PdtPortalApi）共用，空運與海運的代號分開比對。
    /// </summary>
    public static class SjlCustomerPolicy
    {
        /// <summary>
        /// 空運客戶代號，對應客戶主檔 SYS_CUST 的 OLD_CODE。
        /// </summary>
        public static readonly IReadOnlyList<string> AirCustCodes = new[]
        {
            "00002", // 上海捷利
            "00019", // 廣東捷利
            "00064", // 菜鳥(捷利海轉空)
            "00017"  // 韓國捷利
        };

        /// <summary>
        /// 海運客戶代號，對應客戶主檔 SYS_CUST 的 CUST_CODE。
        /// </summary>
        public static readonly IReadOnlyList<string> SeaCustCodes = new[]
        {
            "CN00027", // 上海捷利
            "CN00032", // 廣東捷利
            "CN00060", // 捷利
            "CN00063"  // 捷利菜鳥
        };

        /// <summary>
        /// 判斷貨件是否屬於捷利。
        /// </summary>
        /// <param name="dataType">進口方式。</param>
        /// <param name="custCode">貨件的客戶代號。</param>
        /// <returns>屬於捷利時回傳 true；不明貨件回傳 false。</returns>
        public static bool IsSjlCustomer(string dataType, string custCode)
        {
            var code = custCode?.Trim() ?? string.Empty;
            switch (dataType)
            {
                case "空運":
                    return AirCustCodes.Contains(code, StringComparer.OrdinalIgnoreCase);
                case "海運":
                    return SeaCustCodes.Contains(code, StringComparer.OrdinalIgnoreCase);
                default:
                    return false;
            }
        }
    }
}
