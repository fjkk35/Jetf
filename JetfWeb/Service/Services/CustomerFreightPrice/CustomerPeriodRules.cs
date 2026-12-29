using Service.Data;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Service.Services.CustomerFreightPrice
{
    /// <summary>
    /// 起迄日期的規則，運價與各項費用共用，不連線資料庫。
    /// </summary>
    public static class CustomerPeriodRules
    {
        /// <summary>
        /// 找出起迄日期重疊的資料；只要有一天相同就算重疊，沒有時為 null。
        /// </summary>
        /// <param name="records">不可重疊的全部資料。</param>
        /// <param name="id">要略過的識別碼，修改時為自己；新增時為 null。</param>
        /// <param name="startDate">開始日期。</param>
        /// <param name="endDate">結束日期。</param>
        /// <returns>重疊的資料中開始日期最早的一筆。</returns>
        public static TEntity FindOverlapping<TEntity>(IEnumerable<TEntity> records, int? id, DateTime startDate, DateTime endDate)
            where TEntity : CustomerPeriodEntity
        {
            return records
                .Where(x => x.Id != id && x.StartDate <= endDate && x.EndDate >= startDate)
                .OrderBy(x => x.StartDate)
                .FirstOrDefault();
        }

        /// <summary>
        /// 指定日期是否適用；開始與結束當天都算適用。
        /// </summary>
        /// <param name="record">運價或費用。</param>
        /// <param name="date">日期，不含時間。</param>
        public static bool IsEffective(CustomerPeriodEntity record, DateTime date) => record.StartDate <= date && record.EndDate >= date;
    }
}
