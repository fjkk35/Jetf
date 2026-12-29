using Service.Data;
using Service.Services.CustomerFreightPrice.Domain;
using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.EntityFrameworkCore;
using System.Linq;

namespace Service.Services.CustomerFreightPrice
{
    /// <summary>
    /// 將一個客戶的運價與費用複製給其他客戶。
    /// </summary>
    public sealed partial class CustomerFreightPriceService
    {
        /// <summary>
        /// 取得客戶可以複製的運價與費用，包含已過期的。
        /// </summary>
        /// <param name="custType">客戶類型。</param>
        /// <param name="custCode">客戶代號。</param>
        public CustomerCopySource GetCopySource(string custType, string custCode)
        {
            if (string.IsNullOrWhiteSpace(custType) || string.IsNullOrWhiteSpace(custCode))
            {
                throw new ArgumentException("未提供客戶");
            }

            return new CustomerCopySource
            {
                Prices = Search(new CustomerFreightPriceQueryRequest { CustType = custType, CustCode = custCode }),
                ServiceFees = GetServiceFees(custType, custCode),
                CodFees = GetCodFees(custType, custCode),
                ContainerFees = GetContainerFees(custType, custCode)
            };
        }

        /// <summary>
        /// 將選擇的運價與費用複製給其他客戶；日期重疊的不複製也不覆蓋，列在結果中。
        /// </summary>
        /// <param name="request">要複製的資料與客戶。</param>
        /// <returns>複製的筆數與沒有複製的資料。</returns>
        public CustomerCopyResult CopyToCustomers(CustomerCopyRequest request)
        {
            CustomerCopyRules.NormalizeAndValidate(request);
            FillCustomerNames(request.Targets);

            var result = new CustomerCopyResult();

            // 檢查日期重疊後到寫入前，不可有其他人新增這些客戶的資料；任何一筆失敗就全部不寫入。
            using (var transaction = JetfDb.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                AddCopies(JetfDb.CustomerFreightPrices, JetfDb.CustomerFreightPrices.Include(x => x.Details), CustomerCopyRules.Price, request.PriceIds, request.Targets, result);
                AddCopies(JetfDb.CustomerServiceFees, JetfDb.CustomerServiceFees, CustomerCopyRules.ServiceFee, request.ServiceFeeIds, request.Targets, result);
                AddCopies(JetfDb.CustomerCodFees, JetfDb.CustomerCodFees, CustomerCopyRules.CodFee, request.CodFeeIds, request.Targets, result);
                AddCopies(JetfDb.CustomerContainerFees, JetfDb.CustomerContainerFees, CustomerCopyRules.ContainerFee, request.ContainerFeeIds, request.Targets, result);
                JetfDb.SaveChanges();
                transaction.Commit();
            }

            return result;
        }

        /// <summary>
        /// 確認客戶都在客戶清單內並填入名稱，不在時拋出 ArgumentException。
        /// </summary>
        private void FillCustomerNames(List<CustomerCopyTarget> targets)
        {
            var options = _customerSelection.GetOptions();
            var names = options.SeaCustomers.Concat(options.AirCustomers)
                .ToLookup(x => CustomerFreightPriceMapper.GetCustomerKey(x.Type, x.CustCode), x => x.CustName, StringComparer.OrdinalIgnoreCase);
            foreach (var target in targets)
            {
                var key = CustomerFreightPriceMapper.GetCustomerKey(target.CustType, target.CustCode);
                if (!names.Contains(key))
                {
                    throw new ArgumentException($"客戶不屬於所選類型：{target.CustCode}");
                }

                target.CustName = names[key].First();
            }
        }

        /// <summary>
        /// 讀取一種資料並加入要新增的複本；來源已被刪除時拋出 InvalidOperationException。
        /// </summary>
        private void AddCopies<TEntity>(
            DbSet<TEntity> records,
            IQueryable<TEntity> sourceQuery,
            CustomerCopyKind<TEntity> kind,
            List<int> ids,
            List<CustomerCopyTarget> targets,
            CustomerCopyResult result)
            where TEntity : CustomerPeriodEntity
        {
            if (ids.Count == 0)
            {
                return;
            }

            var sources = sourceQuery.AsNoTracking().Where(x => ids.Contains(x.Id)).ToList();
            if (sources.Count != ids.Count)
            {
                throw new InvalidOperationException($"要複製的{kind.Name}已被刪除，請關閉視窗後重新操作");
            }

            var custCodes = targets.Select(x => x.CustCode).ToList();
            var existing = records.AsNoTracking().Where(x => custCodes.Contains(x.CustCode)).ToList();
            var copies = CustomerCopyRules.Copy(kind, sources, existing, targets, result);
            foreach (var copy in copies)
            {
                copy.CreatedUser = _currentUser.UserId;
                copy.CreatedTime = DateTime.Now;
            }

            records.AddRange(copies);
        }
    }
}
