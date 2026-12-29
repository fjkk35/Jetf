using Service.Data;
using Service.EnumTax;
using Service.Extensions;
using Service.Services.CustomerFreightPrice.Domain;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Service.Services.CustomerFreightPrice
{
    /// <summary>
    /// 將客戶運價與費用轉成畫面使用的資料，不連線資料庫。
    /// </summary>
    public static class CustomerFreightPriceMapper
    {
        /// <summary>
        /// 轉換客戶運價，並帶入客戶名稱與客戶全部的費用（包含已過期的，日期由新到舊）。
        /// </summary>
        /// <param name="prices">客戶運價。</param>
        /// <param name="seaNames">海運客戶代號對應的名稱。</param>
        /// <param name="airNames">空運客戶代號對應的名稱。</param>
        /// <param name="serviceFees">作業服務費，可包含其他客戶的。</param>
        /// <param name="codFees">代收手續費，可包含其他客戶的。</param>
        /// <param name="containerFees">櫃務費，可包含其他客戶的。</param>
        /// <returns>順序與 prices 相同的畫面資料。</returns>
        public static List<CustomerFreightPriceItem> ToItems(
            IEnumerable<CustomerFreightPriceEntity> prices,
            IReadOnlyDictionary<string, string> seaNames,
            IReadOnlyDictionary<string, string> airNames,
            IEnumerable<CustomerServiceFeeEntity> serviceFees,
            IEnumerable<CustomerCodFeeEntity> codFees,
            IEnumerable<CustomerContainerFeeEntity> containerFees)
        {
            var seaType = CustomerType.SEA.ToString();
            var serviceFeeItems = GroupByCustomer(serviceFees, ToServiceFeeItem);
            var codFeeItems = GroupByCustomer(codFees, ToCodFeeItem);
            var containerFeeItems = GroupByCustomer(containerFees, ToContainerFeeItem);
            return prices
                .Select(x =>
                {
                    var item = ToItem(x, x.CustType == seaType ? seaNames : airNames);
                    var customerKey = GetCustomerKey(x.CustType, x.CustCode);
                    item.ServiceFees = serviceFeeItems[customerKey].ToList();
                    item.CodFees = codFeeItems[customerKey].ToList();
                    item.ContainerFees = containerFeeItems[customerKey].ToList();
                    return item;
                })
                .ToList();
        }

        /// <summary>
        /// 轉換一筆作業服務費。
        /// </summary>
        /// <param name="fee">作業服務費。</param>
        public static CustomerServiceFeeItem ToServiceFeeItem(CustomerServiceFeeEntity fee)
        {
            return FillPeriod(new CustomerServiceFeeItem { Rate = fee.Rate }, fee);
        }

        /// <summary>
        /// 轉換一筆代收手續費。
        /// </summary>
        /// <param name="fee">代收手續費。</param>
        public static CustomerCodFeeItem ToCodFeeItem(CustomerCodFeeEntity fee)
        {
            var item = new CustomerCodFeeItem
            {
                BaseAmount = fee.BaseAmount,
                BaseFee = fee.BaseFee,
                ExtraAmount = fee.ExtraAmount,
                ExtraFee = fee.ExtraFee
            };
            return FillPeriod(item, fee);
        }

        /// <summary>
        /// 轉換一筆櫃務費。
        /// </summary>
        /// <param name="fee">櫃務費。</param>
        public static CustomerContainerFeeItem ToContainerFeeItem(CustomerContainerFeeEntity fee)
        {
            return FillPeriod(new CustomerContainerFeeItem { FeePerContainer = fee.FeePerContainer }, fee);
        }

        /// <summary>
        /// 客戶類型與客戶代號組成的查詢鍵；不同類型可能有相同的客戶代號。
        /// </summary>
        /// <param name="custType">客戶類型。</param>
        /// <param name="custCode">客戶代號。</param>
        public static string GetCustomerKey(string custType, string custCode) => $"{custType}|{custCode}";

        /// <summary>
        /// 費用依客戶分組，每個客戶的日期由新到舊；以 GetCustomerKey 的結果查詢。
        /// </summary>
        private static ILookup<string, TItem> GroupByCustomer<TEntity, TItem>(IEnumerable<TEntity> fees, Func<TEntity, TItem> toItem)
            where TEntity : CustomerPeriodEntity
        {
            return fees
                .OrderByDescending(x => x.StartDate)
                .ToLookup(x => GetCustomerKey(x.CustType, x.CustCode), toItem, StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// 轉換一筆客戶運價與全部明細，不含依客戶設定的費用。
        /// </summary>
        private static CustomerFreightPriceItem ToItem(CustomerFreightPriceEntity price, IReadOnlyDictionary<string, string> customerNames)
        {
            return new CustomerFreightPriceItem
            {
                Id = price.Id,
                CustType = price.CustType,
                CustTypeName = price.CustType == CustomerType.SEA.ToString() ? CustomerType.SEA.ToDescription() : CustomerType.AIR.ToDescription(),
                CustCode = price.CustCode,
                CustName = customerNames.TryGetValue(price.CustCode, out var name) ? name : string.Empty,
                Supplier = price.Supplier.ToString(),
                SupplierName = price.Supplier.ToDescription(),
                JobType = price.JobType.ToString(),
                JobTypeName = price.JobType.ToDescription(),
                BillingType = price.BillingType.ToString(),
                BillingTypeName = price.BillingType.ToDescription(),
                WeightRounding = price.WeightRounding.ToString(),
                WeightRoundingName = price.WeightRounding.ToDescription(),
                WeightDecimals = price.WeightDecimals,
                StartDate = FormatDate(price.StartDate),
                EndDate = FormatDate(price.EndDate),
                Details = price.Details
                    .OrderBy(x => x.Area)
                    .ThenBy(x => x.WeightTo)
                    .Select(x => new CustomerFreightPriceDetailItem
                    {
                        Area = x.Area?.ToString(),
                        AreaName = x.Area?.ToDescription(),
                        WeightFrom = x.WeightFrom,
                        WeightTo = x.WeightTo,
                        ExtraWeightFrom = x.ExtraWeightFrom,
                        BaseFee = x.BaseFee,
                        ExtraWeightUnit = x.ExtraWeightUnit,
                        ExtraFee = x.ExtraFee
                    })
                    .ToList()
            };
        }

        /// <summary>
        /// 填入識別碼、起迄日期與今天是否適用。
        /// </summary>
        private static TItem FillPeriod<TItem>(TItem item, CustomerPeriodEntity fee)
            where TItem : CustomerFeeItem
        {
            item.Id = fee.Id;
            item.StartDate = FormatDate(fee.StartDate);
            item.EndDate = FormatDate(fee.EndDate);
            item.IsCurrent = CustomerPeriodRules.IsEffective(fee, DateTime.Today);
            return item;
        }

        /// <summary>
        /// 日期轉成畫面使用的 yyyy-MM-dd。
        /// </summary>
        private static string FormatDate(DateTime date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}
