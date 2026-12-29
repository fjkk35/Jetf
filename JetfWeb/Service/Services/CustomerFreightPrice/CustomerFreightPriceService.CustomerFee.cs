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
    /// 作業服務費、代收手續費、櫃務費：依客戶設定，與各筆運價的起迄日期無關。
    /// </summary>
    public sealed partial class CustomerFreightPriceService
    {
        /// <summary>
        /// 取得客戶全部的作業服務費，包含已過期的。
        /// </summary>
        /// <param name="custType">客戶類型。</param>
        /// <param name="custCode">客戶代號。</param>
        /// <returns>日期由新到舊的作業服務費。</returns>
        public List<CustomerServiceFeeItem> GetServiceFees(string custType, string custCode)
        {
            return GetFees(JetfDb.CustomerServiceFees, custType, custCode, ToServiceFeeItem);
        }

        /// <summary>
        /// 新增或修改作業服務費；修改時不可更換客戶。
        /// </summary>
        /// <param name="request">作業服務費資料。</param>
        public void SaveServiceFee(CustomerServiceFeeSaveRequest request)
        {
            CustomerServiceFeeRules.NormalizeAndValidate(request);
            SaveFee(JetfDb.CustomerServiceFees, request, CustomerServiceFeeRules.FeeName, CustomerServiceFeeRules.Describe, fee =>
            {
                fee.Rate = request.Rate.Value;
            });
        }

        /// <summary>
        /// 刪除作業服務費。
        /// </summary>
        /// <param name="id">作業服務費識別碼。</param>
        public void DeleteServiceFee(int id)
        {
            DeleteFee(JetfDb.CustomerServiceFees, id, CustomerServiceFeeRules.FeeName);
        }

        /// <summary>
        /// 取得客戶全部的代收手續費，包含已過期的。
        /// </summary>
        /// <param name="custType">客戶類型。</param>
        /// <param name="custCode">客戶代號。</param>
        /// <returns>日期由新到舊的代收手續費。</returns>
        public List<CustomerCodFeeItem> GetCodFees(string custType, string custCode)
        {
            return GetFees(JetfDb.CustomerCodFees, custType, custCode, ToCodFeeItem);
        }

        /// <summary>
        /// 新增或修改代收手續費；修改時不可更換客戶。
        /// </summary>
        /// <param name="request">代收手續費資料。</param>
        public void SaveCodFee(CustomerCodFeeSaveRequest request)
        {
            CustomerCodFeeRules.NormalizeAndValidate(request);
            SaveFee(JetfDb.CustomerCodFees, request, CustomerCodFeeRules.FeeName, CustomerCodFeeRules.Describe, fee =>
            {
                fee.BaseAmount = request.BaseAmount.Value;
                fee.BaseFee = request.BaseFee.Value;
                fee.ExtraAmount = request.ExtraAmount.Value;
                fee.ExtraFee = request.ExtraFee.Value;
            });
        }

        /// <summary>
        /// 刪除代收手續費。
        /// </summary>
        /// <param name="id">代收手續費識別碼。</param>
        public void DeleteCodFee(int id)
        {
            DeleteFee(JetfDb.CustomerCodFees, id, CustomerCodFeeRules.FeeName);
        }

        /// <summary>
        /// 取得客戶全部的櫃務費，包含已過期的。
        /// </summary>
        /// <param name="custType">客戶類型。</param>
        /// <param name="custCode">客戶代號。</param>
        /// <returns>日期由新到舊的櫃務費。</returns>
        public List<CustomerContainerFeeItem> GetContainerFees(string custType, string custCode)
        {
            return GetFees(JetfDb.CustomerContainerFees, custType, custCode, ToContainerFeeItem);
        }

        /// <summary>
        /// 新增或修改櫃務費；修改時不可更換客戶。
        /// </summary>
        /// <param name="request">櫃務費資料。</param>
        public void SaveContainerFee(CustomerContainerFeeSaveRequest request)
        {
            CustomerContainerFeeRules.NormalizeAndValidate(request);
            SaveFee(JetfDb.CustomerContainerFees, request, CustomerContainerFeeRules.FeeName, CustomerContainerFeeRules.Describe, fee =>
            {
                fee.FeePerContainer = request.FeePerContainer.Value;
            });
        }

        /// <summary>
        /// 刪除櫃務費。
        /// </summary>
        /// <param name="id">櫃務費識別碼。</param>
        public void DeleteContainerFee(int id)
        {
            DeleteFee(JetfDb.CustomerContainerFees, id, CustomerContainerFeeRules.FeeName);
        }

        /// <summary>
        /// 取得客戶同一種費用的全部紀錄，日期由新到舊。
        /// </summary>
        private static List<TItem> GetFees<TEntity, TItem>(DbSet<TEntity> fees, string custType, string custCode, Func<TEntity, TItem> toItem)
            where TEntity : CustomerPeriodEntity
        {
            return fees
                .AsNoTracking()
                .Where(x => x.CustType == custType && x.CustCode == custCode)
                .OrderByDescending(x => x.StartDate)
                .ToList()
                .Select(toItem)
                .ToList();
        }

        /// <summary>
        /// 檢查日期重疊後新增或修改費用；apply 填入各費用自己的欄位。
        /// </summary>
        private void SaveFee<TEntity>(DbSet<TEntity> fees, CustomerFeeSaveRequest request, string feeName, Func<TEntity, string> describe, Action<TEntity> apply)
            where TEntity : CustomerPeriodEntity, new()
        {
            // 檢查日期重疊後到寫入前，不可有其他人新增同客戶的資料。
            using (var transaction = JetfDb.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                var customerFees = fees
                    .Where(x => x.CustType == request.CustType && x.CustCode == request.CustCode)
                    .ToList();
                TEntity fee;
                if (request.Id.HasValue)
                {
                    fee = customerFees.FirstOrDefault(x => x.Id == request.Id.Value);
                    if (fee == null)
                    {
                        throw new InvalidOperationException($"找不到{feeName}");
                    }

                    fee.UpdatedUser = _currentUser.UserId;
                    fee.UpdatedTime = DateTime.Now;
                }
                else
                {
                    EnsureCustomerExists(request.CustType, request.CustCode);
                    fee = fees.Add(new TEntity
                    {
                        CustType = request.CustType,
                        CustCode = request.CustCode,
                        CreatedUser = _currentUser.UserId,
                        CreatedTime = DateTime.Now
                    }).Entity;
                }

                CustomerFeeRules.EnsureNotOverlapping(request, customerFees, describe);
                fee.StartDate = request.StartDate.Value;
                fee.EndDate = request.EndDate.Value;
                apply(fee);
                JetfDb.SaveChanges();
                transaction.Commit();
            }
        }

        /// <summary>
        /// 刪除一筆費用，找不到時拋出 InvalidOperationException。
        /// </summary>
        private void DeleteFee<TEntity>(DbSet<TEntity> fees, int id, string feeName)
            where TEntity : CustomerPeriodEntity
        {
            var fee = fees.FirstOrDefault(x => x.Id == id);
            if (fee == null)
            {
                throw new InvalidOperationException($"找不到{feeName}");
            }

            fees.Remove(fee);
            JetfDb.SaveChanges();
        }

        /// <summary>
        /// 取得今天適用的費用，以 GetCustomerKey 的結果查詢。
        /// </summary>
        private static ILookup<string, TEntity> GetCurrentFees<TEntity>(DbSet<TEntity> fees)
            where TEntity : CustomerPeriodEntity
        {
            var today = DateTime.Today;
            return fees
                .AsNoTracking()
                .Where(x => x.StartDate <= today && x.EndDate >= today)
                .ToList()
                .ToLookup(x => GetCustomerKey(x.CustType, x.CustCode), StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// 客戶類型與客戶代號組成的查詢鍵；不同類型可能有相同的客戶代號。
        /// </summary>
        private static string GetCustomerKey(string custType, string custCode) => $"{custType}|{custCode}";

        /// <summary>
        /// 轉換一筆作業服務費。
        /// </summary>
        private static CustomerServiceFeeItem ToServiceFeeItem(CustomerServiceFeeEntity fee)
        {
            return FillPeriod(new CustomerServiceFeeItem { Rate = fee.Rate }, fee);
        }

        /// <summary>
        /// 轉換一筆代收手續費。
        /// </summary>
        private static CustomerCodFeeItem ToCodFeeItem(CustomerCodFeeEntity fee)
        {
            return FillPeriod(new CustomerCodFeeItem { BaseAmount = fee.BaseAmount, BaseFee = fee.BaseFee, ExtraAmount = fee.ExtraAmount, ExtraFee = fee.ExtraFee }, fee);
        }

        /// <summary>
        /// 轉換一筆櫃務費。
        /// </summary>
        private static CustomerContainerFeeItem ToContainerFeeItem(CustomerContainerFeeEntity fee)
        {
            return FillPeriod(new CustomerContainerFeeItem { FeePerContainer = fee.FeePerContainer }, fee);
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
    }
}
