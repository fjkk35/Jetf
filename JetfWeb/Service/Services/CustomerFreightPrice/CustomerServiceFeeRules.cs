using Service.Data;
using Service.Services.CustomerFreightPrice.Domain;
using static Service.Services.CustomerFreightPrice.FreightInputCheck;

namespace Service.Services.CustomerFreightPrice
{
    /// <summary>
    /// 作業服務費的檢查規則，不連線資料庫。
    /// </summary>
    public static class CustomerServiceFeeRules
    {
        /// <summary>
        /// 費用名稱，用於訊息。
        /// </summary>
        public const string FeeName = "作業服務費";

        /// <summary>
        /// 作業服務費百分比的上限。
        /// </summary>
        private const decimal MaxRate = 100m;

        /// <summary>
        /// 作業服務費百分比的小數位數上限，與資料表欄位相同。
        /// </summary>
        private const int RateDecimals = 2;

        /// <summary>
        /// 整理並檢查輸入資料，不正確時拋出說明原因的 ArgumentException。
        /// </summary>
        /// <param name="request">作業服務費資料。</param>
        public static void NormalizeAndValidate(CustomerServiceFeeSaveRequest request)
        {
            CustomerFeeRules.NormalizeAndValidate(request, FeeName);
            Require(request.Rate.HasValue, "請輸入作業服務費 %");
            Require(request.Rate >= 0 && request.Rate <= MaxRate, $"作業服務費 % 必須介於 0 到 {MaxRate}");
            Require(decimal.Round(request.Rate.Value, RateDecimals) == request.Rate, $"作業服務費 % 最多 {RateDecimals} 位小數");
        }

        /// <summary>
        /// 費用內容的簡短說明，用於日期重疊的訊息。
        /// </summary>
        /// <param name="fee">作業服務費。</param>
        public static string Describe(CustomerServiceFeeEntity fee) => $"{fee.Rate:0.##}%";
    }
}
