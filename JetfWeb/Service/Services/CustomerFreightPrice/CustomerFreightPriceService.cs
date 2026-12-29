using Service.Data;
using Service.EnumTax;
using Service.Extensions;
using Service.Models;
using Service.Services.CustomerFreightPrice.Domain;
using Service.Services.ReconciliationCustomerSelection;
using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Linq;

namespace Service.Services.CustomerFreightPrice
{
    /// <summary>
    /// 客戶運價建檔（應收費用）的查詢、新增、修改與刪除服務。
    /// </summary>
    public sealed partial class CustomerFreightPriceService : _BaseService
    {
        private readonly ICurrentUser _currentUser;
        private readonly ReconciliationCustomerSelectionService _customerSelection;

        /// <summary>
        /// 建立客戶運價服務。
        /// </summary>
        /// <param name="jetfDbContext">Jetf 資料庫內容。</param>
        /// <param name="dataCenterDbContext">DataCenter 資料庫內容。</param>
        /// <param name="currentUser">目前登入者。</param>
        /// <param name="customerSelection">海運、空運客戶清單。</param>
        public CustomerFreightPriceService(
            JetfDbContext jetfDbContext,
            DataCenterDbContext dataCenterDbContext,
            ICurrentUser currentUser,
            ReconciliationCustomerSelectionService customerSelection)
            : base(jetfDbContext, dataCenterDbContext)
        {
            _currentUser = currentUser;
            _customerSelection = customerSelection;
        }

        /// <summary>
        /// 取得畫面的下拉選項。
        /// </summary>
        public CustomerFreightPriceOptions GetOptions()
        {
            var customers = _customerSelection.GetOptions();
            return new CustomerFreightPriceOptions
            {
                Customers = customers.SeaCustomers.Concat(customers.AirCustomers).ToList(),
                Suppliers = EnumHelper.GetOptions<FreightSupplier>().ToList(),
                JobTypes = EnumHelper.GetOptions<FreightJobType>().ToList(),
                BillingTypes = EnumHelper.GetOptions<FreightBillingType>().ToList(),
                WeightRoundings = EnumHelper.GetOptions<FreightWeightRounding>().ToList(),
                WeightDecimals = Enumerable.Range(0, CustomerFreightPriceRules.MaxWeightDecimals + 1).ToList(),
                Areas = EnumHelper.GetOptions<FreightArea>().ToList()
            };
        }

        /// <summary>
        /// 查詢客戶運價，不含明細。
        /// </summary>
        /// <param name="request">查詢條件。</param>
        /// <returns>依運價編號（Id）排序的客戶運價。</returns>
        public List<CustomerFreightPriceItem> Search(CustomerFreightPriceQueryRequest request)
        {
            var custType = request?.CustType?.Trim();
            var custCode = request?.CustCode?.Trim();
            var supplier = request?.Supplier;
            var jobType = request?.JobType;

            var prices = JetfDb.CustomerFreightPrices
                .AsNoTracking()
                .WhereIf(!string.IsNullOrEmpty(custType), x => x.CustType == custType)
                .WhereIf(!string.IsNullOrEmpty(custCode), x => x.CustCode == custCode)
                .WhereIf(supplier.HasValue, x => x.Supplier == supplier.Value)
                .WhereIf(jobType.HasValue, x => x.JobType == jobType.Value)
                .OrderBy(x => x.Id)
                .ToList();

            return ToItems(prices);
        }

        /// <summary>
        /// 取得一筆客戶運價，供修改視窗使用。
        /// </summary>
        /// <param name="id">客戶運價識別碼。</param>
        public CustomerFreightPriceItem GetDetail(int id)
        {
            var price = JetfDb.CustomerFreightPrices
                .AsNoTracking()
                .Include(x => x.Details)
                .FirstOrDefault(x => x.Id == id);
            if (price == null)
            {
                throw new InvalidOperationException("找不到客戶運價");
            }

            return ToItems(new List<CustomerFreightPriceEntity> { price }).Single();
        }

        /// <summary>
        /// 新增或修改客戶運價，明細以這次送出的內容取代。
        /// </summary>
        /// <param name="request">客戶運價資料。</param>
        public void Save(CustomerFreightPriceSaveRequest request)
        {
            CustomerFreightPriceRules.NormalizeAndValidate(request);

            // 檢查日期重疊後到寫入前，不可有其他人新增相同客戶、供應商、作業類型的資料。
            using (var transaction = JetfDb.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                var price = FindOrCreate(request.Id);
                if (price.CustType != request.CustType || price.CustCode != request.CustCode)
                {
                    EnsureCustomerExists(request.CustType, request.CustCode);
                }

                CustomerFreightPriceRules.EnsureNotOverlapping(request, GetSameKeyPrices(request));

                price.CustType = request.CustType;
                price.CustCode = request.CustCode;
                price.Supplier = request.Supplier.Value;
                price.JobType = request.JobType.Value;
                price.BillingType = request.BillingType.Value;
                price.WeightRounding = request.WeightRounding.Value;
                price.WeightDecimals = request.WeightDecimals.Value;
                price.StartDate = request.StartDate.Value;
                price.EndDate = request.EndDate.Value;

                JetfDb.CustomerFreightPriceDetails.RemoveRange(price.Details.ToList());
                foreach (var detail in CustomerFreightPriceRules.BuildDetails(request.Details, price.WeightDecimals))
                {
                    price.Details.Add(detail);
                }

                JetfDb.SaveChanges();
                transaction.Commit();
            }
        }

        /// <summary>
        /// 刪除客戶運價與全部明細。
        /// </summary>
        /// <param name="id">客戶運價識別碼。</param>
        public void Delete(int id)
        {
            var price = Find(id);
            JetfDb.CustomerFreightPriceDetails.RemoveRange(price.Details.ToList());
            JetfDb.CustomerFreightPrices.Remove(price);
            JetfDb.SaveChanges();
        }

        /// <summary>
        /// 取得可修改的客戶運價與明細，找不到時拋出 InvalidOperationException。
        /// </summary>
        private CustomerFreightPriceEntity Find(int id)
        {
            var price = JetfDb.CustomerFreightPrices.Include(x => x.Details).FirstOrDefault(x => x.Id == id);
            if (price == null)
            {
                throw new InvalidOperationException("找不到客戶運價");
            }

            return price;
        }

        /// <summary>
        /// 有識別碼時取得原資料並記錄修改人員與時間，沒有時建立新資料並記錄建立人員與時間。
        /// </summary>
        private CustomerFreightPriceEntity FindOrCreate(int? id)
        {
            if (id.HasValue)
            {
                var price = Find(id.Value);
                price.UpdatedUser = _currentUser.UserId;
                price.UpdatedTime = DateTime.Now;
                return price;
            }

            return JetfDb.CustomerFreightPrices.Add(new CustomerFreightPriceEntity
            {
                CreatedUser = _currentUser.UserId,
                CreatedTime = DateTime.Now,
                Details = new List<CustomerFreightPriceDetailEntity>()
            }).Entity;
        }

        /// <summary>
        /// 確認客戶在所選類型（海運或空運）的客戶清單內，不在時拋出 ArgumentException。
        /// </summary>
        private void EnsureCustomerExists(string custType, string custCode)
        {
            var options = _customerSelection.GetOptions();
            var customers = custType == CustomerType.SEA.ToString() ? options.SeaCustomers : options.AirCustomers;
            if (!customers.Any(x => string.Equals(x.CustCode, custCode, StringComparison.OrdinalIgnoreCase)))
            {
                throw new ArgumentException($"客戶不屬於所選類型：{custCode}");
            }
        }

        /// <summary>
        /// 取得相同客戶、供應商、作業類型的全部運價，用來檢查日期重疊。
        /// </summary>
        private List<CustomerFreightPriceEntity> GetSameKeyPrices(CustomerFreightPriceSaveRequest request)
        {
            return JetfDb.CustomerFreightPrices
                .AsNoTracking()
                .Where(x => x.CustType == request.CustType &&
                            x.CustCode == request.CustCode &&
                            x.Supplier == request.Supplier.Value &&
                            x.JobType == request.JobType.Value)
                .ToList();
        }

        /// <summary>
        /// 補上客戶名稱與今天適用的作業服務費、代收手續費、櫃務費，轉成畫面使用的資料。
        /// </summary>
        private List<CustomerFreightPriceItem> ToItems(List<CustomerFreightPriceEntity> prices)
        {
            var seaType = CustomerType.SEA.ToString();
            var seaNames = GetSeaCustomerNames(prices.Where(x => x.CustType == seaType).Select(x => x.CustCode));
            var airNames = GetAirCustomerNames(prices.Where(x => x.CustType != seaType).Select(x => x.CustCode));
            var serviceFees = GetCurrentFees(JetfDb.CustomerServiceFees);
            var codFees = GetCurrentFees(JetfDb.CustomerCodFees);
            var containerFees = GetCurrentFees(JetfDb.CustomerContainerFees);
            return prices
                .Select(x =>
                {
                    var item = ToItem(x, x.CustType == seaType ? seaNames : airNames);
                    var customerKey = GetCustomerKey(x.CustType, x.CustCode);
                    item.ServiceFeeRate = serviceFees[customerKey].FirstOrDefault()?.Rate;
                    item.CodFee = codFees[customerKey].Select(ToCodFeeItem).FirstOrDefault();
                    item.FeePerContainer = containerFees[customerKey].FirstOrDefault()?.FeePerContainer;
                    return item;
                })
                .ToList();
        }

        /// <summary>
        /// 轉換一筆客戶運價，不含依客戶設定的費用；沒有載入明細時，Details 為 null。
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
                Details = price.Details?
                    .OrderBy(x => x.Area)
                    .ThenBy(x => x.WeightTo)
                    .Select(x => new CustomerFreightPriceDetailItem
                    {
                        Area = x.Area?.ToString(),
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
        /// 日期轉成畫面使用的 yyyy-MM-dd。
        /// </summary>
        private static string FormatDate(DateTime date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}
