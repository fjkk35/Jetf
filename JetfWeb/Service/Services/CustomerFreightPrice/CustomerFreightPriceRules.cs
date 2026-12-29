using Service.Data;
using Service.EnumTax;
using Service.Extensions;
using Service.Services.CustomerFreightPrice.Domain;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using static Service.Services.CustomerFreightPrice.FreightInputCheck;

namespace Service.Services.CustomerFreightPrice
{
    /// <summary>
    /// 客戶運價的檢查與重量段推算規則，不連線資料庫。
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
        /// 依地區與重量排序，並推算每一段的重量段起：第一段從最小重量單位開始，之後接在前一段的重量段止後面，因此不會重疊或中斷。
        /// </summary>
        /// <param name="details">已通過檢查的明細。</param>
        /// <param name="weightDecimals">重量小數位數；0 位時最小重量單位為 1，1 位時為 0.1。</param>
        /// <returns>可寫入資料庫的明細。</returns>
        public static List<CustomerFreightPriceDetailEntity> BuildDetails(IEnumerable<CustomerFreightPriceDetailRequest> details, int weightDecimals)
        {
            var unit = new decimal(1, 0, 0, false, (byte)weightDecimals);
            var result = new List<CustomerFreightPriceDetailEntity>();
            foreach (var area in details.GroupBy(x => x.Area).OrderBy(x => x.Key))
            {
                var weightFrom = unit;
                foreach (var detail in area.OrderBy(x => x.WeightTo))
                {
                    result.Add(new CustomerFreightPriceDetailEntity
                    {
                        Area = detail.Area,
                        WeightFrom = weightFrom,
                        WeightTo = detail.WeightTo.Value,
                        ExtraWeightFrom = detail.ExtraWeightFrom.Value,
                        BaseFee = detail.BaseFee.Value,
                        ExtraWeightUnit = detail.ExtraWeightUnit.Value,
                        ExtraFee = detail.ExtraFee.Value
                    });
                    weightFrom = detail.WeightTo.Value + unit;
                }
            }

            return result;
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
        /// 檢查每一筆明細，以及同地區的重量段止是否重複。
        /// </summary>
        private static void ValidateDetails(List<CustomerFreightPriceDetailRequest> details, int weightDecimals)
        {
            for (var index = 0; index < details.Count; index++)
            {
                ValidateDetail(details[index], weightDecimals, $"第 {index + 1} 筆明細：");
            }

            var duplicate = details.GroupBy(x => new { x.Area, x.WeightTo }).FirstOrDefault(x => x.Count() > 1);
            if (duplicate != null)
            {
                var areaName = duplicate.Key.Area?.ToDescription() ?? "不分地區";
                throw new ArgumentException($"地區「{areaName}」的重量段止 {FormatNumber(duplicate.Key.WeightTo.Value)} 重複");
            }
        }

        /// <summary>
        /// 檢查一筆明細；position 是錯誤訊息開頭的位置說明，例如「第 1 筆明細：」。
        /// </summary>
        private static void ValidateDetail(CustomerFreightPriceDetailRequest detail, int weightDecimals, string position)
        {
            Require(detail != null, $"{position}沒有內容");
            Require(!detail.Area.HasValue || IsDefined(detail.Area), $"{position}地區不正確");
            RequireAmount(detail.WeightTo, weightDecimals, $"{position}重量段止");
            Require(detail.WeightTo > 0, $"{position}重量段止必須大於 0");
            RequireAmount(detail.ExtraWeightFrom, AmountDecimals, $"{position}續重起");
            RequireAmount(detail.BaseFee, AmountDecimals, $"{position}基本運費");
            RequireAmount(detail.ExtraWeightUnit, AmountDecimals, $"{position}續重KG");
            RequireAmount(detail.ExtraFee, AmountDecimals, $"{position}加價");
            Require(detail.ExtraFee == 0 || detail.ExtraWeightUnit > 0, $"{position}有加價時，續重KG 必須大於 0");
        }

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
