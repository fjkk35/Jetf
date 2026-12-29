using Service.Data;
using Service.Services.CustomerFreightPrice.Domain;
using static Service.Services.CustomerFreightPrice.FreightInputCheck;

namespace Service.Services.CustomerFreightPrice
{
    /// <summary>
    /// 代收手續費的檢查規則，不連線資料庫。
    /// </summary>
    public static class CustomerCodFeeRules
    {
        /// <summary>
        /// 費用名稱，用於訊息。
        /// </summary>
        public const string FeeName = "代收手續費";

        /// <summary>
        /// 整理並檢查輸入資料，不正確時拋出說明原因的 ArgumentException。
        /// </summary>
        /// <param name="request">代收手續費資料。</param>
        public static void NormalizeAndValidate(CustomerCodFeeSaveRequest request)
        {
            CustomerFeeRules.NormalizeAndValidate(request, FeeName);
            RequireAmount(request.BaseAmount, AmountDecimals, "代收貨款金額");
            Require(request.BaseAmount > 0, "代收貨款金額必須大於 0");
            RequireAmount(request.BaseFee, AmountDecimals, "手續費");
            RequireAmount(request.ExtraAmount, AmountDecimals, "每加金額");
            RequireAmount(request.ExtraFee, AmountDecimals, "另加金額");
            Require(request.ExtraFee == 0 || request.ExtraAmount > 0, "有另加金額時，每加金額必須大於 0");
        }

        /// <summary>
        /// 費用內容的簡短說明，用於日期重疊的訊息。
        /// </summary>
        /// <param name="fee">代收手續費。</param>
        public static string Describe(CustomerCodFeeEntity fee) => $"{fee.BaseAmount:#,0.##} 元內 {fee.BaseFee:#,0.##} 元";
    }
}
