using Service.Data;
using Service.EnumTax;
using Service.Services.CustomerFreightPrice.Domain;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using static Service.Services.CustomerFreightPrice.FreightInputCheck;

namespace Service.Services.CustomerFreightPrice
{
    /// <summary>
    /// 客戶運價的檢查與明細轉換規則，不連線資料庫。
    /// </summary>
    public static class CustomerFreightPriceRules
    {
        /// <summary>
        /// 重量小數位數的上限，與資料表欄位的小數位數相同。
        /// </summary>
        public const int MaxWeightDecimals = 2;

        /// <summary>
        /// 整理並檢查輸入資料，不正確時拋出說明原因的 ArgumentException。
        /// </summary>
        /// <param name="request">客戶運價資料。</param>
        public static void NormalizeAndValidate(CustomerFreightPriceSaveRequest request)
        {
            if (request == null)
            {
                throw new ArgumentException("未提供客戶運價資料");
            }

            Normalize(request);
            ValidateRequest(request);
            ValidateDetails(request.Details, request.WeightDecimals.Value);
        }

        /// <summary>
        /// 檢查運價起迄日期是否重疊，重疊時拋出 ArgumentException；相同客戶、供應商、作業類型同一天只能有一筆運價。
        /// </summary>
        /// <param name="request">已通過檢查的客戶運價資料。</param>
        /// <param name="sameKeyPrices">相同客戶、供應商、作業類型的全部運價；修改時會略過自己。</param>
        public static void EnsureNotOverlapping(CustomerFreightPriceSaveRequest request, IEnumerable<CustomerFreightPriceEntity> sameKeyPrices)
        {
            var overlapped = CustomerPeriodRules.FindOverlapping(sameKeyPrices, request.Id, request.StartDate.Value, request.EndDate.Value);
            if (overlapped != null)
            {
                throw new ArgumentException($"相同客戶、供應商、作業類型的運價日期重疊，運價編號 {overlapped.Id}：{overlapped.StartDate:yyyy-MM-dd} ~ {overlapped.EndDate:yyyy-MM-dd}");
            }
        }

        /// <summary>
        /// 轉成可寫入資料庫的明細，依地區與重量排序。
        /// </summary>
        /// <param name="details">已通過檢查的明細。</param>
        public static List<CustomerFreightPriceDetailEntity> BuildDetails(IEnumerable<CustomerFreightPriceDetailRequest> details)
        {
            return details
                .OrderBy(x => x.Area)
                .ThenBy(x => x.WeightFrom)
                .Select(x => new CustomerFreightPriceDetailEntity
                {
                    Area = x.Area,
                    WeightFrom = x.WeightFrom.Value,
                    WeightTo = x.WeightTo.Value,
                    ExtraWeightFrom = x.ExtraWeightFrom.Value,
                    BaseFee = x.BaseFee.Value,
                    ExtraWeightUnit = x.ExtraWeightUnit.Value,
                    ExtraFee = x.ExtraFee.Value
                })
                .ToList();
        }

        /// <summary>
        /// 去除客戶類型與客戶代號的前後空白、客戶類型轉大寫，日期只保留年月日。
        /// </summary>
        private static void Normalize(CustomerFreightPriceSaveRequest request)
        {
            request.CustType = (request.CustType ?? string.Empty).Trim().ToUpperInvariant();
            request.CustCode = (request.CustCode ?? string.Empty).Trim();
            request.StartDate = request.StartDate?.Date;
            request.EndDate = request.EndDate?.Date;
        }

        /// <summary>
        /// 檢查主檔欄位。
        /// </summary>
        private static void ValidateRequest(CustomerFreightPriceSaveRequest request)
        {
            Require(Enum.GetNames(typeof(CustomerType)).Contains(request.CustType), "請選擇客戶類型");
            Require(request.CustCode.Length > 0, "請選擇客戶");
            Require(IsDefined(request.Supplier), "請選擇供應商名稱");
            Require(IsDefined(request.JobType), "請選擇作業類型");
            Require(IsDefined(request.BillingType), "請選擇計費類型");
            Require(IsDefined(request.WeightRounding), "請選擇重量進位方式");
            Require(request.WeightDecimals >= 0 && request.WeightDecimals <= MaxWeightDecimals, "請選擇重量小數位數");
            RequirePeriod(request.StartDate, request.EndDate);
            Require(request.Details != null && request.Details.Count > 0, "請至少新增一筆運價明細");
        }

        /// <summary>
        /// 檢查每一筆明細，以及同地區的重量段是否相接。
        /// </summary>
        private static void ValidateDetails(List<CustomerFreightPriceDetailRequest> details, int weightDecimals)
        {
            for (var index = 0; index < details.Count; index++)
            {
                ValidateDetail(details[index], weightDecimals, GetPosition(index));
            }

            ValidateWeightRanges(details, weightDecimals);
        }

        /// <summary>
        /// 檢查同地區的重量段是否相接：第一段從最小重量單位開始，之後是前一段的重量段止加上最小重量單位，因此不會重疊或中斷。
        /// </summary>
        private static void ValidateWeightRanges(List<CustomerFreightPriceDetailRequest> details, int weightDecimals)
        {
            // 0 位小數時最小重量單位為 1，1 位時為 0.1，2 位時為 0.01。
            var unit = new decimal(1, 0, 0, false, (byte)weightDecimals);
            foreach (var area in details.GroupBy(x => x.Area))
            {
                CustomerFreightPriceDetailRequest previous = null;
                foreach (var detail in area.OrderBy(x => x.WeightFrom))
                {
                    var expected = (previous?.WeightTo ?? 0) + unit;
                    var reason = previous == null ? string.Empty : $"（上一筆重量段止 {FormatNumber(previous.WeightTo.Value)} + {FormatNumber(unit)}）";
                    Require(detail.WeightFrom == expected, $"{GetPosition(details.IndexOf(detail))}重量段起應為 {FormatNumber(expected)}{reason}");
                    previous = detail;
                }
            }
        }

        /// <summary>
        /// 檢查一筆明細；position 是錯誤訊息開頭的位置說明，例如「第 1 筆明細：」。
        /// </summary>
        private static void ValidateDetail(CustomerFreightPriceDetailRequest detail, int weightDecimals, string position)
        {
            Require(detail != null, $"{position}沒有內容");
            Require(!detail.Area.HasValue || IsDefined(detail.Area), $"{position}地區不正確");
            RequireAmount(detail.WeightFrom, weightDecimals, $"{position}重量段起");
            RequireAmount(detail.WeightTo, weightDecimals, $"{position}重量段止");
            Require(detail.WeightTo >= detail.WeightFrom, $"{position}重量段止不可小於重量段起");
            RequireAmount(detail.ExtraWeightFrom, AmountDecimals, $"{position}續重起");
            RequireAmount(detail.BaseFee, AmountDecimals, $"{position}基本運費");
            RequireAmount(detail.ExtraWeightUnit, AmountDecimals, $"{position}續重KG");
            RequireAmount(detail.ExtraFee, AmountDecimals, $"{position}加價");
            Require(detail.ExtraFee == 0 || detail.ExtraWeightUnit > 0, $"{position}有加價時，續重KG 必須大於 0");
        }

        /// <summary>
        /// 錯誤訊息開頭的位置說明；index 從 0 開始，顯示的筆數與畫面序號相同。
        /// </summary>
        private static string GetPosition(int index) => $"第 {index + 1} 筆明細：";

        /// <summary>
        /// 是否有值，而且是列舉中有定義的選項。
        /// </summary>
        private static bool IsDefined<TEnum>(TEnum? value) where TEnum : struct, Enum
        {
            return value.HasValue && Enum.IsDefined(typeof(TEnum), value.Value);
        }

        /// <summary>
        /// 轉成錯誤訊息顯示的數字，不顯示多餘的 0。
        /// </summary>
        private static string FormatNumber(decimal value) => value.ToString("0.##", CultureInfo.InvariantCulture);
    }
}
