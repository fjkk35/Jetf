using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using Service.Services.CoupangReportForm;
using Service.Tests.Support;
using System;
using System.Collections;
using System.Linq;
using Xunit;

namespace Service.Tests.Reports
{
    /// <summary>酷澎報表：找出表頭並把查到的時間寫回原檔。</summary>
    public sealed class CoupangReportTests
    {
        [Fact]
        public void 表頭可換行且只回寫有值的欄位()
        {
            var service = Target.Create(typeof(CoupangReportFormService));
            var workbook = new XSSFWorkbook();
            workbook.CreateSheet("無關頁籤");
            var sheet = workbook.CreateSheet("資料");
            Workbooks.Set(sheet, 0, 0, "說明");
            foreach (var (text, column) in new[] { "Invoice\nID", "CCOUT\n出艙時間", "NCC切結書時間", "姓名", "電話" }.Select((text, column) => (text, column)))
                Workbooks.Set(sheet, 1, column, text);
            Workbooks.Set(sheet, 2, 0, " INV1 ");
            Workbooks.Set(sheet, 2, 3, "原姓名");
            Workbooks.Set(sheet, 3, 1, "沒有單號");

            var sheets = (IList)Target.Call(service, "GetReportSheets", workbook);

            dynamic Get(object target, string name) => target.GetType().GetProperty(name).GetValue(target);
            var report = Assert.Single(sheets.Cast<object>());
            var row = Assert.Single(((IEnumerable)Get(report, "Rows")).Cast<object>());
            Assert.Equal(1, (int)Get(report, "SheetIndex"));
            Assert.Equal("INV1", (string)Get(row, "InvoiceId"));
            Assert.True((bool)Get(row, "NeedsNccApprovalTime"));

            row.GetType().GetProperty("CcoutTime").SetValue(row, new DateTime(2026, 1, 2, 3, 4, 5));
            row.GetType().GetProperty("Phone").SetValue(row, "新電話");
            row.GetType().GetProperty("Name").SetValue(row, "");
            Target.Call(service, "ApplyRows", workbook, sheets);

            Assert.Equal(new DateTime(2026, 1, 2, 3, 4, 5), sheet.GetRow(2).GetCell(1).DateCellValue);
            Assert.Equal(("原姓名", "新電話"), (sheet.GetRow(2).GetCell(3).StringCellValue, sheet.GetRow(2).GetCell(4).StringCellValue));
            Assert.Null(sheet.GetRow(2).GetCell(2));
        }
    }
}
