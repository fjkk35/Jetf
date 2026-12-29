using Service.Data;
using Service.EnumTax;
using Service.Models.SeaTaxCheck;
using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Linq;

namespace Service.Services.SeaTaxCheck
{
    public class SeaTaxCheckService
    {
        private readonly JetfDbContext _jetfDbContext;
        private readonly DropDownListService _dropDownListService;

        /// <summary>
        /// 初始化海運稅金檢核服務。
        /// </summary>
        /// <param name="jetfDbContext">費用主檔的資料庫內容。</param>
        /// <param name="dropDownListService">提供海運稅金種類的下拉選單服務。</param>
        public SeaTaxCheckService(JetfDbContext jetfDbContext, DropDownListService dropDownListService)
        {
            _jetfDbContext = jetfDbContext;
            _dropDownListService = dropDownListService;
        }

        /// <summary>
        /// 依日期查詢來源類型為 1 的費用主檔，取各作業區的最新修改時間。
        /// </summary>
        /// <param name="date">查詢日期。</param>
        /// <returns>排除連捷的作業區清單；沒有修改時間的作業區仍會列出。</returns>
        public List<SeaTaxCheckRow> Search(DateTime date)
        {
            var dataDate = date.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
            var executionTimes = _jetfDbContext.FeeMasters.AsNoTracking()
                .Where(row => row.DataDate == dataDate && row.SourceType == "1")
                .GroupBy(row => row.Source)
                .Select(group => new { Source = group.Key, ExecutedAt = group.Max(row => row.ModiftyDate) })
                .ToLookup(row => row.Source, row => row.ExecutedAt);

            return _dropDownListService.GetSeaTaxTypeList()
                .Where(item => item.Value != nameof(SeaTaxType.UNIJ))
                .Select(item => new SeaTaxCheckRow
                {
                    workArea = item.Text,
                    executedAt = executionTimes[item.Value].SingleOrDefault()?.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)
                }).ToList();
        }
    }
}
