using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using Service.Data;
using Service.Extensions;
using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using System.IO;
using System.Linq;

namespace Service.Services.CoupangReportForm
{
    public class CoupangReportFormService : _BaseService
    {
        /// <summary>
        /// 初始化 Coupang 批量查詢服務。
        /// </summary>
        /// <param name="jetfDbContext">捷豐資料庫內容。</param>
        /// <param name="dataCenterDbContext">DATA_CENTER 資料庫內容。</param>
        public CoupangReportFormService(JetfDbContext jetfDbContext, DataCenterDbContext dataCenterDbContext)
            : base(jetfDbContext, dataCenterDbContext)
        {
        }

        /// <summary>
        /// 讀取上傳的 Coupang 報表，查詢並回填缺少的欄位。
        /// </summary>
        /// <param name="filePath">上傳的 Excel 檔案路徑。</param>
        /// <returns>回填後的 Excel 活頁簿。</returns>
        public IWorkbook BuildWorkbook(string filePath)
        {
            IWorkbook workbook;
            using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read))
            {
                workbook = new XSSFWorkbook(fs);
            }

            // 先定位各工作表的表頭與資料列位置，後續直接回寫原 workbook，避免改變上傳檔案排序。
            var sheets = GetReportSheets(workbook);
            if (!sheets.Any())
            {
                throw new Exception("找不到必要欄位：INVOICEID、CCOUT出艙時間");
            }

            var rows = sheets
                .SelectMany(x => x.Rows)
                .Where(x => !string.IsNullOrWhiteSpace(x.InvoiceId))
                .ToList();

            if (!rows.Any())
            {
                return workbook;
            }

            // 只補需要查詢的欄位值，最後再依原 Sheet/RowIndex 回填到 Excel。
            FillRows(rows);
            FillNccApprovalTimes(rows);
            ApplyRows(workbook, sheets);
            return workbook;
        }

        /// <summary>
        /// 讀取含有必要欄位的工作表，記錄原始欄位與資料列位置。
        /// </summary>
        /// <param name="workbook">上傳的 Excel 活頁簿。</param>
        /// <returns>可回填的工作表及其資料列。</returns>
        private List<CoupangReportSheet> GetReportSheets(IWorkbook workbook)
        {
            var result = new List<CoupangReportSheet>();

            for (var i = 0; i < workbook.NumberOfSheets; i++)
            {
                var sheet = workbook.GetSheetAt(i);
                // 表頭不固定在第 1 列，所以逐列掃描到必要欄位為止。
                var header = FindHeader(sheet);
                if (header == null)
                {
                    continue;
                }

                var rows = new List<CoupangReportRow>();
                for (var rowIndex = header.HeaderRowIndex + 1; rowIndex <= sheet.LastRowNum; rowIndex++)
                {
                    var row = sheet.GetRow(rowIndex);
                    if (row == null)
                    {
                        continue;
                    }

                    var invoiceId = row.GetCellData(header.InvoiceIdColumn);
                    if (string.IsNullOrWhiteSpace(invoiceId))
                    {
                        continue;
                    }

                    // 保留原本 RowIndex，下載時只更新儲存格內容，不搬動資料列。
                    rows.Add(new CoupangReportRow
                    {
                        RowIndex = rowIndex,
                        InvoiceId = invoiceId.Trim(),
                        Ccout = row.GetCellData(header.CcoutColumn),
                        NeedsNccApprovalTime = header.NccApprovalTimeColumn >= 0 &&
                            string.IsNullOrWhiteSpace(row.GetCellData(header.NccApprovalTimeColumn)),
                        Name = header.NameColumn >= 0 ? row.GetCellData(header.NameColumn) : string.Empty,
                        Phone = header.PhoneColumn >= 0 ? row.GetCellData(header.PhoneColumn) : string.Empty
                    });
                }

                result.Add(new CoupangReportSheet
                {
                    SheetIndex = i,
                    Header = header,
                    Rows = rows
                });
            }

            return result;
        }

        /// <summary>
        /// 定位包含 INVOICEID 與 CCOUT 出艙時間的表頭及各欄位。
        /// </summary>
        /// <param name="sheet">要檢查的工作表。</param>
        /// <returns>表頭位置。若找不到必要欄位則回傳 null。</returns>
        private CoupangReportHeader FindHeader(ISheet sheet)
        {
            if (sheet == null)
            {
                return null;
            }

            for (var rowIndex = 0; rowIndex <= sheet.LastRowNum; rowIndex++)
            {
                var row = sheet.GetRow(rowIndex);
                if (row == null)
                {
                    continue;
                }

                var header = new CoupangReportHeader
                {
                    HeaderRowIndex = rowIndex,
                    InvoiceIdColumn = -1,
                    CcoutColumn = -1,
                    NccApprovalTimeColumn = -1,
                    NameColumn = -1,
                    PhoneColumn = -1
                };

                for (var cellIndex = 0; cellIndex < row.LastCellNum; cellIndex++)
                {
                    // 欄名可能含換行或空白，正規化後比對，避免 Excel 表頭換行造成抓不到欄位。
                    var text = NormalizeHeader(row.GetCellData(cellIndex));
                    if (text == "INVOICEID")
                    {
                        header.InvoiceIdColumn = cellIndex;
                    }
                    else if (text == "CCOUT出艙時間")
                    {
                        header.CcoutColumn = cellIndex;
                    }
                    else if (text == "NCC切結書時間")
                    {
                        header.NccApprovalTimeColumn = cellIndex;
                    }
                    else if (text == "姓名")
                    {
                        header.NameColumn = cellIndex;
                    }
                    else if (text == "電話")
                    {
                        header.PhoneColumn = cellIndex;
                    }
                }

                if (header.InvoiceIdColumn >= 0 && header.CcoutColumn >= 0)
                {
                    return header;
                }
            }

            return null;
        }

        /// <summary>
        /// 查詢出艙時間，並在找不到出艙紀錄時補上缺少的姓名與電話。
        /// </summary>
        /// <param name="rows">報表資料列。</param>
        private void FillRows(List<CoupangReportRow> rows)
        {
            // 需求只要求 CCOUT 出艙時間空白時才查詢，原本有值的列不覆蓋。
            var ccoutEmptyRows = rows
                .Where(x => string.IsNullOrWhiteSpace(x.Ccout))
                .ToList();

            var invoiceIds = ccoutEmptyRows
                .Select(x => x.InvoiceId)
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (!invoiceIds.Any())
            {
                return;
            }

            // 第一優先以 CLEARANCE_INFO.MERGE_NUMBER = INVOICEID 查 SIGN_OUT_TIME。
            var clearanceLookup = GetClearanceLookup(invoiceIds);
            // CLEARANCE_INFO 找不到時，才改查 ORIGINALLIST.TRACKINGNO = INVOICEID。
            var originalInvoiceIds = invoiceIds
                .Where(x => !clearanceLookup.ContainsKey(x))
                .ToList();
            var originalLookup = GetOriginalLookup(originalInvoiceIds);

            foreach (var row in ccoutEmptyRows)
            {
                DateTime? signOutTime;
                if (clearanceLookup.TryGetValue(row.InvoiceId, out signOutTime) && signOutTime.HasValue)
                {
                    row.CcoutTime = signOutTime.Value;
                    continue;
                }

                CoupangOriginalInfo original;
                if (originalLookup.TryGetValue(row.InvoiceId, out original))
                {
                    // ORIGINALLIST 的出艙時間不可用；CLEARANCE_INFO 找不到時，CCOUT 維持空白。
                    // 姓名、電話只補空白欄位；上傳檔原本有值時保留客戶提供的內容。
                    if (string.IsNullOrWhiteSpace(row.Name))
                    {
                        row.Name = original.Recipient;
                    }

                    if (string.IsNullOrWhiteSpace(row.Phone))
                    {
                        row.Phone = original.RecPhone;
                    }
                }
            }
        }

        /// <summary>
        /// 以 INVOICEID 比對 HAWB_NO，為空白的 NCC 切結書時間補上最新核准時間。
        /// </summary>
        /// <param name="rows">報表資料列。</param>
        private void FillNccApprovalTimes(List<CoupangReportRow> rows)
        {
            var pendingRows = rows.Where(x => x.NeedsNccApprovalTime).ToList();
            var approvalDic = pendingRows
                .Select(x => x.InvoiceId)
                .Distinct()
                .Batch(1000)
                .SelectMany(QueryNccApprovals)
                .GroupBy(x => x.HawbNo)
                .ToDictionary(x => x.Key, x => x.Max(y => y.ApprovalTime));

            foreach (var row in pendingRows)
            {
                if (approvalDic.TryGetValue(row.InvoiceId, out var approvalTime))
                {
                    row.NccApprovalTime = approvalTime;
                }
            }
        }

        /// <summary>
        /// 透過 Entity Framework 查詢一批分提單號的 NCC 核准時間。
        /// </summary>
        /// <param name="hawbNos">此批次要查詢的分提單號。</param>
        /// <returns>回覆代碼為 32 且具有核准時間的紀錄。</returns>
        private IEnumerable<CoupangNccApproval> QueryNccApprovals(List<string> hawbNos)
        {
            return DataCenterDb.EtlApprovalOrders
                .AsNoTracking()
                .Where(x => x.ReplyCode == 32 && x.ApprovalTime.HasValue && hawbNos.Contains(x.HawbNo))
                .Select(x => new CoupangNccApproval
                {
                    HawbNo = x.HawbNo,
                    ApprovalTime = x.ApprovalTime.Value
                });
        }

        /// <summary>
        /// 以 INVOICEID 比對 CLEARANCE_INFO 的合併單號，查詢最新出艙時間。
        /// </summary>
        /// <param name="invoiceIds">要查詢的 INVOICEID 清單。</param>
        /// <returns>依合併單號索引的出艙時間。</returns>
        private Dictionary<string, DateTime?> GetClearanceLookup(List<string> invoiceIds)
        {
            // 使用 WhereBulkContains 建暫存表批次比對，避免大量 IN 條件或逐筆 DB round trip。
            return DataCenterDb.ClearanceInfos
                .AsNoTracking()
                .Where(x => x.SignOutTime != null)
                .WhereBulkContains(DataCenterDb, invoiceIds, x => x.MergeNumber, x => x)
                .Where(x => !string.IsNullOrWhiteSpace(x.MergeNumber))
                .GroupBy(x => x.MergeNumber, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(
                    x => x.Key,
                    x => x.OrderByDescending(y => y.SignOutTime).Select(y => y.SignOutTime).FirstOrDefault(),
                    StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// 以 INVOICEID 比對 ORIGINALLIST 的運單號，查詢收件人姓名與電話。
        /// </summary>
        /// <param name="invoiceIds">要查詢的 INVOICEID 清單。</param>
        /// <returns>依運單號索引的收件人資料。</returns>
        private Dictionary<string, CoupangOriginalInfo> GetOriginalLookup(List<string> invoiceIds)
        {
            if (!invoiceIds.Any())
            {
                return new Dictionary<string, CoupangOriginalInfo>(StringComparer.OrdinalIgnoreCase);
            }

            // 備援查詢只帶回姓名、電話；ORIGINALLIST.SignOutTime 固定空白，不用來補 CCOUT。
            return DataCenterDb.OriginalLists
                .AsNoTracking()
                .WhereBulkContains(DataCenterDb, invoiceIds, x => x.TrackingNo, x => x)
                .Where(x => !string.IsNullOrWhiteSpace(x.TrackingNo))
                .GroupBy(x => x.TrackingNo, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(
                    x => x.Key,
                    x =>
                    {
                        var first = x.OrderByDescending(y => y.Id).First();
                        return new CoupangOriginalInfo
                        {
                            Recipient = first.Recipient,
                            RecPhone = first.RecPhone
                        };
                    },
                    StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// 將查詢結果回填至活頁簿的原始工作表與儲存格。
        /// </summary>
        /// <param name="workbook">要回填的 Excel 活頁簿。</param>
        /// <param name="sheets">包含欄位位置及回填資料的工作表清單。</param>
        private void ApplyRows(IWorkbook workbook, List<CoupangReportSheet> sheets)
        {
            var dateStyle = workbook.CreateCellStyle();
            dateStyle.DataFormat = workbook.CreateDataFormat().GetFormat("yyyy/mm/dd hh:mm:ss");

            // 依原本 SheetIndex/RowIndex 回寫欄位，保留上傳檔案既有排序與其他欄位內容。
            foreach (var sheetData in sheets)
            {
                var sheet = workbook.GetSheetAt(sheetData.SheetIndex);
                foreach (var data in sheetData.Rows)
                {
                    var row = sheet.GetRow(data.RowIndex);
                    if (row == null)
                    {
                        continue;
                    }

                    if (data.CcoutTime.HasValue)
                    {
                        var ccoutCell = row.GetCell(sheetData.Header.CcoutColumn) ?? row.CreateCell(sheetData.Header.CcoutColumn);
                        ccoutCell.SetCellValue(data.CcoutTime.Value);
                        ccoutCell.CellStyle = dateStyle;
                    }

                    if (data.NccApprovalTime.HasValue)
                    {
                        var column = sheetData.Header.NccApprovalTimeColumn;
                        var approvalCell = row.GetCell(column) ?? row.CreateCell(column);
                        approvalCell.SetCellValue(data.NccApprovalTime.Value);
                        approvalCell.CellStyle = dateStyle;
                    }

                    if (sheetData.Header.NameColumn >= 0 && !string.IsNullOrWhiteSpace(data.Name))
                    {
                        var nameCell = row.GetCell(sheetData.Header.NameColumn) ?? row.CreateCell(sheetData.Header.NameColumn);
                        nameCell.SetCellValue(data.Name);
                    }

                    if (sheetData.Header.PhoneColumn >= 0 && !string.IsNullOrWhiteSpace(data.Phone))
                    {
                        var phoneCell = row.GetCell(sheetData.Header.PhoneColumn) ?? row.CreateCell(sheetData.Header.PhoneColumn);
                        phoneCell.SetCellValue(data.Phone);
                    }
                }
            }
        }

        /// <summary>
        /// 移除表頭文字中的空白字元並轉成大寫，供欄位比對使用。
        /// </summary>
        /// <param name="value">原始表頭文字。</param>
        /// <returns>正規化後的表頭文字。</returns>
        private static string NormalizeHeader(string value)
        {
            return new string((value ?? string.Empty)
                .Where(x => !char.IsWhiteSpace(x))
                .ToArray())
                .Trim()
                .ToUpperInvariant();
        }

        private sealed class CoupangReportSheet
        {
            public int SheetIndex { get; set; }
            public CoupangReportHeader Header { get; set; }
            public List<CoupangReportRow> Rows { get; set; }
        }

        private sealed class CoupangOriginalInfo
        {
            public string Recipient { get; set; }
            public string RecPhone { get; set; }
        }
    }
}
