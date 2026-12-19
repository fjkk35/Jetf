using NPOI.SS.Util;
using NPOI.XSSF.UserModel;
using Service.Data;
using Service.Extensions;
using Service.Models;
using Service.Services.SeaShenzhenOriginal.Domain;
using System;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.IO;
using System.Linq;

namespace Service.Services.SeaShenzhenOriginal
{
    /// <summary>
    /// 查詢及維護新遞主號的清關日期。
    /// </summary>
    public class SeaShenzhenClearanceDateService : _BaseService
    {
        private readonly ICurrentUser _currentUser;
        private const string VersionConflict = "此主號的資料已異動，請重新查詢後再修改";

        public SeaShenzhenClearanceDateService(JetfDbContext jetfDbContext, DataCenterDbContext dataCenterDbContext, ICurrentUser currentUser)
            : base(jetfDbContext, dataCenterDbContext)
        {
            _currentUser = currentUser;
        }

        private static string ValidateDateRange(SeaShenzhenClearanceDateQueryRequest request)
        {
            if (request.DataDateStart?.Date > request.DataDateEnd?.Date)
            {
                return "匯入日期起日不可晚於迄日";
            }
            if (request.ClearanceDateStart?.Date > request.ClearanceDateEnd?.Date)
            {
                return "清關日期起日不可晚於迄日";
            }
            return null;
        }

        /// <summary>清單與 Excel 共用篩選及排序，日期範圍包含起迄日。</summary>
        private IOrderedQueryable<SeaShenzhenClearanceDateEntity> BuildQuery(SeaShenzhenClearanceDateQueryRequest request)
        {
            var dataStart = request.DataDateStart?.Date;
            var dataEnd = request.DataDateEnd?.Date;
            var clearanceStart = request.ClearanceDateStart?.Date;
            var clearanceEnd = request.ClearanceDateEnd?.Date;

            IQueryable<SeaShenzhenClearanceDateEntity> query = JetfDb.SeaShenzhenClearanceDates.AsNoTracking();
            if (dataStart.HasValue)
            {
                query = query.Where(x => x.DataDate >= dataStart.Value);
            }
            if (dataEnd.HasValue)
            {
                query = query.Where(x => x.DataDate <= dataEnd.Value);
            }
            if (clearanceStart.HasValue)
            {
                query = query.Where(x => x.ClearanceDate >= clearanceStart.Value);
            }
            if (clearanceEnd.HasValue)
            {
                query = query.Where(x => x.ClearanceDate <= clearanceEnd.Value);
            }
            if (request.HasClearanceDate.HasValue)
            {
                query = query.Where(x => x.ClearanceDate.HasValue == request.HasClearanceDate.Value);
            }

            return query.OrderByDescending(x => x.DataDate)
                .ThenBy(x => x.DataType)
                .ThenBy(x => x.MainNumber);
        }

        /// <summary>依匯入日期、清關日期及填寫狀態分頁查詢。</summary>
        public ResponseModel Search(SeaShenzhenClearanceDateQueryRequest request)
        {
            var error = ValidateDateRange(request);
            if (error != null)
            {
                return new ResponseModel(error);
            }

            var query = BuildQuery(request);
            var total = query.Count();
            var pageSize = Math.Min(Math.Max(request.PageSize, 1), 100);
            // 修改日期後，該列可能不再符合條件，最後一頁可能消失。
            var lastPage = Math.Max(1, (int)Math.Ceiling((double)total / pageSize));
            var page = Math.Min(Math.Max(request.PageIndex, 1), lastPage);
            var rows = query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList()
                .Select(x => new SeaShenzhenClearanceDateRow(x))
                .ToList();

            return new ResponseModel(new { Data = rows, TotalCount = total, PageIndex = page });
        }

        /// <summary>匯出所有符合條件的主號，不套用畫面分頁。</summary>
        public ResponseModel ExportExcel(SeaShenzhenClearanceDateQueryRequest request)
        {
            var error = ValidateDateRange(request);
            if (error != null)
            {
                return new ResponseModel(error);
            }

            var rows = BuildQuery(request)
                .Select(x => new { x.DataDate, x.DataType, x.MainNumber, x.ClearanceDate })
                .ToList();
            if (rows.Count == 0)
            {
                return new ResponseModel("查無符合條件的清關日期資料");
            }

            using (var stream = new MemoryStream())
            {
                var workbook = new XSSFWorkbook();
                var sheet = workbook.CreateSheet("新遞清關日期");
                var headers = new[] { "匯入日期", "報關行", "主號", "清關日期" };
                NpoiCell.CreateHeaderCells(sheet.CreateRow(0), headers, NpoiStyle.CreateHeaderStyle(workbook));
                sheet.CreateFreezePane(0, 1);
                sheet.SetAutoFilter(new CellRangeAddress(0, rows.Count, 0, headers.Length - 1));
                sheet.SetColumnWidth(0, 16 * 256);
                sheet.SetColumnWidth(1, 14 * 256);
                sheet.SetColumnWidth(2, Math.Max(24, rows.Max(x => x.MainNumber.Length) + 3) * 256);
                sheet.SetColumnWidth(3, 16 * 256);

                var dateStyle = NpoiStyle.CreateDateTimeStyle(workbook, "yyyy-mm-dd");
                var textStyle = NpoiStyle.CreateDataStyle(workbook);
                var index = 1;
                foreach (var item in rows)
                {
                    var row = sheet.CreateRow(index++);
                    NpoiCell.CreateDateTimeCell(row, 0, item.DataDate, dateStyle);
                    NpoiCell.CreateCell(row, 1, item.DataType.ToDescription(), textStyle);
                    NpoiCell.CreateCell(row, 2, item.MainNumber, textStyle);
                    if (item.ClearanceDate.HasValue)
                    {
                        NpoiCell.CreateDateTimeCell(row, 3, item.ClearanceDate, dateStyle);
                    }
                }

                workbook.Write(stream);
                return new ResponseModel(stream.ToArray());
            }
        }

        /// <summary>只修改指定主號的清關日期及修改紀錄。</summary>
        public ResponseModel Update(string mainNumber, DateTime clearanceDate, string version)
        {
            if (string.IsNullOrWhiteSpace(mainNumber) || string.IsNullOrWhiteSpace(version))
            {
                return new ResponseModel("請重新查詢主號");
            }

            mainNumber = mainNumber.Trim();
            var entity = JetfDb.SeaShenzhenClearanceDates.SingleOrDefault(x => x.MainNumber == mainNumber);
            if (entity == null || Convert.ToBase64String(entity.RowVersion) != version)
            {
                return new ResponseModel(VersionConflict);
            }

            entity.ClearanceDate = clearanceDate.Date;
            entity.ModifiedUser = _currentUser.UserId;
            entity.ModifiedTime = DateTime.Now;
            try
            {
                JetfDb.SaveChanges();
                return new ResponseModel();
            }
            catch (DbUpdateConcurrencyException)
            {
                return new ResponseModel(VersionConflict);
            }
        }
    }
}
