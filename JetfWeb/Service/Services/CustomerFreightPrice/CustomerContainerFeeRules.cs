using Service.Data;
using Service.Services.CustomerFreightPrice.Domain;
using static Service.Services.CustomerFreightPrice.FreightInputCheck;

namespace Service.Services.CustomerFreightPrice
{
    /// <summary>
    /// 櫃務費的檢查規則，不連線資料庫。
    /// </summary>
    public static class CustomerContainerFeeRules
    {
        /// <summary>
        /// 費用名稱，用於訊息。
        /// </summary>
        public const string FeeName = "櫃務費";

        /// <summary>
        /// 整理並檢查輸入資料，不正確時拋出說明原因的 ArgumentException。
        /// </summary>
        /// <param name="request">櫃務費資料。</param>
        public static void NormalizeAndValidate(CustomerContainerFeeSaveRequest request)
        {
            CustomerFeeRules.NormalizeAndValidate(request, FeeName);
            RequireAmount(request.FeePerContainer, AmountDecimals, "每櫃金額");
        }

        /// <summary>
        /// 費用內容的簡短說明，用於日期重疊的訊息。
        /// </summary>
        /// <param name="fee">櫃務費。</param>
        public static string Describe(CustomerContainerFeeEntity fee) => $"每櫃 {fee.FeePerContainer:#,0.##} 元";
    }
}
