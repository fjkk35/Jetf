using Service.Data;
using Service.EnumTax;
using Service.Services.CustomerFreightPrice.Domain;
using System;
using System.Collections.Generic;
using System.Linq;
using static Service.Services.CustomerFreightPrice.FreightInputCheck;

namespace Service.Services.CustomerFreightPrice
{
    /// <summary>
    /// 依客戶設定、有起迄日期的費用共用規則，不連線資料庫。
    /// </summary>
    public static class CustomerFeeRules
    {
        /// <summary>
        /// 整理並檢查客戶與起迄日期，不正確時拋出說明原因的 ArgumentException；費用內容由各費用自行檢查。
        /// </summary>
        /// <param name="request">費用資料。</param>
        /// <param name="feeName">費用名稱。</param>
        public static void NormalizeAndValidate(CustomerFeeSaveRequest request, string feeName)
        {
            Require(request != null, $"未提供{feeName}資料");

            request.CustType = (request.CustType ?? string.Empty).Trim().ToUpperInvariant();
            request.CustCode = (request.CustCode ?? string.Empty).Trim();
            request.StartDate = request.StartDate?.Date;
            request.EndDate = request.EndDate?.Date;

            Require(Enum.GetNames(typeof(CustomerType)).Contains(request.CustType), "客戶類型不正確");
            Require(request.CustCode.Length > 0, "未提供客戶");
            RequirePeriod(request.StartDate, request.EndDate);
        }

        /// <summary>
        /// 檢查起迄日期是否與同客戶的其他紀錄重疊，重疊時拋出 ArgumentException；同一種費用同一天只能有一筆。
        /// </summary>
        /// <param name="request">已通過檢查的費用資料。</param>
        /// <param name="customerFees">同客戶、同一種費用的全部紀錄；修改時會略過自己。</param>
        /// <param name="describe">費用內容的簡短說明，用於錯誤訊息。</param>
        public static void EnsureNotOverlapping<TEntity>(CustomerFeeSaveRequest request, IEnumerable<TEntity> customerFees, Func<TEntity, string> describe)
            where TEntity : CustomerPeriodEntity
        {
            var overlapped = CustomerPeriodRules.FindOverlapping(customerFees, request.Id, request.StartDate.Value, request.EndDate.Value);
            if (overlapped != null)
            {
                throw new ArgumentException($"日期與已設定的 {overlapped.StartDate:yyyy-MM-dd} ~ {overlapped.EndDate:yyyy-MM-dd}（{describe(overlapped)}）重疊，請先修改該筆的日期");
            }
        }
    }
}
