using Service.Data;
using Service.EnumTax;
using Service.Extensions;
using Service.Services.CustomerFreightPrice.Domain;
using System;
using System.Collections.Generic;
using System.Linq;
using static Service.Services.CustomerFreightPrice.FreightInputCheck;

namespace Service.Services.CustomerFreightPrice
{
    /// <summary>
    /// 將一個客戶的運價與費用複製給其他客戶的規則，不連線資料庫。
    /// </summary>
    public static class CustomerCopyRules
    {
        /// <summary>
        /// 運價與全部明細；相同供應商、作業類型才不可日期重疊。
        /// </summary>
        public static readonly CustomerCopyKind<CustomerFreightPriceEntity> Price = new CustomerCopyKind<CustomerFreightPriceEntity>(
            "運價",
            x => $"{x.Supplier.ToDescription()}／{x.JobType.ToDescription()}",
            ClonePrice,
            (left, right) => left.Supplier == right.Supplier && left.JobType == right.JobType);

        /// <summary>
        /// 作業服務費。
        /// </summary>
        public static readonly CustomerCopyKind<CustomerServiceFeeEntity> ServiceFee = new CustomerCopyKind<CustomerServiceFeeEntity>(
            CustomerServiceFeeRules.FeeName,
            CustomerServiceFeeRules.Describe,
            x => new CustomerServiceFeeEntity { Rate = x.Rate });

        /// <summary>
        /// 代收手續費。
        /// </summary>
        public static readonly CustomerCopyKind<CustomerCodFeeEntity> CodFee = new CustomerCopyKind<CustomerCodFeeEntity>(
            CustomerCodFeeRules.FeeName,
            CustomerCodFeeRules.Describe,
            x => new CustomerCodFeeEntity
            {
                BaseAmount = x.BaseAmount,
                BaseFee = x.BaseFee,
                ExtraAmount = x.ExtraAmount,
                ExtraFee = x.ExtraFee
            });

        /// <summary>
        /// 櫃務費。
        /// </summary>
        public static readonly CustomerCopyKind<CustomerContainerFeeEntity> ContainerFee = new CustomerCopyKind<CustomerContainerFeeEntity>(
            CustomerContainerFeeRules.FeeName,
            CustomerContainerFeeRules.Describe,
            x => new CustomerContainerFeeEntity { FeePerContainer = x.FeePerContainer });

        /// <summary>
        /// 整理並檢查輸入資料，去除重複的識別碼與客戶，不正確時拋出說明原因的 ArgumentException。
        /// </summary>
        /// <param name="request">複製資料。</param>
        public static void NormalizeAndValidate(CustomerCopyRequest request)
        {
            Require(request != null, "未提供複製資料");

            request.PriceIds = Distinct(request.PriceIds);
            request.ServiceFeeIds = Distinct(request.ServiceFeeIds);
            request.CodFeeIds = Distinct(request.CodFeeIds);
            request.ContainerFeeIds = Distinct(request.ContainerFeeIds);
            request.Targets = (request.Targets ?? new List<CustomerCopyTarget>())
                .Where(x => x != null)
                .Select(x => new CustomerCopyTarget
                {
                    CustType = (x.CustType ?? string.Empty).Trim().ToUpperInvariant(),
                    CustCode = (x.CustCode ?? string.Empty).Trim()
                })
                .GroupBy(x => $"{x.CustType}|{x.CustCode}", StringComparer.OrdinalIgnoreCase)
                .Select(x => x.First())
                .ToList();

            Require(request.PriceIds.Count + request.ServiceFeeIds.Count + request.CodFeeIds.Count + request.ContainerFeeIds.Count > 0, "請選擇要複製的資料");
            Require(request.Targets.Count > 0, "請選擇要複製到的客戶");
            Require(request.Targets.All(x => Enum.GetNames(typeof(CustomerType)).Contains(x.CustType)), "客戶類型不正確");
        }

        /// <summary>
        /// 將資料複製給每個客戶；與客戶已設定的資料日期重疊時不複製，記錄在結果中。
        /// </summary>
        /// <param name="kind">資料種類。</param>
        /// <param name="sources">要複製的資料。</param>
        /// <param name="existing">這些客戶已設定的同種資料。</param>
        /// <param name="targets">要複製到的客戶。</param>
        /// <param name="result">累計筆數與沒有複製的資料。</param>
        /// <returns>要新增的資料，尚未填入建立人員與時間。</returns>
        public static List<TEntity> Copy<TEntity>(
            CustomerCopyKind<TEntity> kind,
            IReadOnlyCollection<TEntity> sources,
            IReadOnlyCollection<TEntity> existing,
            IEnumerable<CustomerCopyTarget> targets,
            CustomerCopyResult result)
            where TEntity : CustomerPeriodEntity
        {
            var copies = new List<TEntity>();
            foreach (var target in targets)
            {
                // 包含這次剛複製的，避免勾選的資料彼此重疊。
                var records = existing
                    .Where(x => x.CustType == target.CustType && string.Equals(x.CustCode, target.CustCode, StringComparison.OrdinalIgnoreCase))
                    .ToList();
                foreach (var source in sources.OrderBy(x => x.StartDate))
                {
                    var overlapped = CustomerPeriodRules.FindOverlapping(records.Where(x => kind.IsSameKey(x, source)), null, source.StartDate, source.EndDate);
                    if (overlapped != null)
                    {
                        result.Skipped.Add(new CustomerCopySkippedItem
                        {
                            CustCode = target.CustCode,
                            CustName = target.CustName,
                            Content = $"{kind.Name} {kind.Describe(source)}",
                            Period = FormatPeriod(source),
                            ExistingPeriod = FormatPeriod(overlapped)
                        });
                        continue;
                    }

                    var copy = kind.Clone(source);
                    copy.CustType = target.CustType;
                    copy.CustCode = target.CustCode;
                    copy.StartDate = source.StartDate;
                    copy.EndDate = source.EndDate;
                    records.Add(copy);
                    copies.Add(copy);
                }
            }

            result.CopiedCount += copies.Count;
            return copies;
        }

        /// <summary>
        /// 複製運價內容與全部明細。
        /// </summary>
        private static CustomerFreightPriceEntity ClonePrice(CustomerFreightPriceEntity price)
        {
            return new CustomerFreightPriceEntity
            {
                Supplier = price.Supplier,
                JobType = price.JobType,
                BillingType = price.BillingType,
                WeightRounding = price.WeightRounding,
                WeightDecimals = price.WeightDecimals,
                Details = price.Details
                    .Select(x => new CustomerFreightPriceDetailEntity
                    {
                        Area = x.Area,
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
        /// 去除重複的識別碼，沒有提供時為空清單。
        /// </summary>
        private static List<int> Distinct(List<int> ids) => (ids ?? new List<int>()).Distinct().ToList();

        /// <summary>
        /// 起迄日期的顯示文字。
        /// </summary>
        private static string FormatPeriod(CustomerPeriodEntity record) => $"{record.StartDate:yyyy-MM-dd} ~ {record.EndDate:yyyy-MM-dd}";
    }
}
