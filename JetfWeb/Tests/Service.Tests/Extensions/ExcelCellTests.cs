using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using Service.Extensions;
using Service.Tests.Support;
using System;
using System.Collections.Generic;
using Xunit;

namespace Service.Tests.Extensions
{
    /// <summary>Excel 讀寫規則，用來確認 NPOI 升級後內容不變。</summary>
    public class ExcelCellTests
    {
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void 讀取各種儲存格型別(bool xlsx)
        {
            var values = new object[] { "  文字  ", 1234, 12.5, new DateTime(2026, 1, 5, 13, 14, 15), true, null };
            using (var stream = xlsx ? Workbooks.Xlsx("資料", values) : Workbooks.Xls("資料", values))
            {
                var row = WorkbookFactory.Create(stream).GetSheet("資料").GetRow(0);

                Assert.Equal("文字", row.GetCellData(0));
                Assert.Equal("1234", row.GetCellData(1));
                Assert.Equal("12.5", row.GetCellData(2));
                Assert.Equal("2026-01-05 13:14:15", row.GetCellData(3));
                Assert.Equal("TRUE", row.GetCellData(4));
                Assert.Equal(string.Empty, row.GetCellData(5));
                Assert.Equal("True", row.GetCellData(4, false));
            }
        }

        [Fact]
        public void 大數字貨號不可變成科學記號()
        {
            using (var stream = Workbooks.Xlsx("資料", new object[] { 7412345678d, 123456789012d }))
            {
                var row = WorkbookFactory.Create(stream).GetSheetAt(0).GetRow(0);
                Assert.Equal("7412345678", row.GetCellData(0));
                Assert.Equal("123456789012", row.GetCellData(1));
            }
        }

        [Theory]
        [InlineData(1233.9999999999998, "1234")]
        [InlineData(434.99999999999994, "435")]
        [InlineData(0.30000000000000004, "0.3")]
        [InlineData(50.4, "50.4")]
        [InlineData(-120, "-120")]
        [InlineData(0, "0")]
        [InlineData(123456789012345, "123456789012345")]
        public void 公式算出的小數誤差不可帶入文字(double value, string expected)
        {
            Assert.Equal(expected, value.ToNumberText());
            using (var stream = Workbooks.Xlsx("資料", new object[] { value }))
            {
                var row = WorkbookFactory.Create(stream).GetSheetAt(0).GetRow(0);
                Assert.Equal(expected, row.GetCell(0).ToCellText());
                Assert.Equal(expected, row.GetCellData(0));
                Assert.Equal(expected, row.GetCellData(0, false));
            }
        }

        [Fact]
        public void 儲存格文字的其他型別與舊格式維持原本內容()
        {
            var values = new object[] { " 文字 ", new DateTime(2026, 1, 5), true, 1233.9999999999998 };
            using (var xlsx = Workbooks.Xlsx("資料", values))
            using (var xls = Workbooks.Xls("資料", values))
            {
                foreach (var row in new[] { WorkbookFactory.Create(xlsx).GetSheetAt(0).GetRow(0), WorkbookFactory.Create(xls).GetSheetAt(0).GetRow(0) })
                {
                    for (var index = 0; index < 3; index++)
                        Assert.Equal(row.GetCell(index).ToString(), row.GetCell(index).ToCellText());
                    Assert.Equal("1234", row.GetCell(3).ToCellText());
                }
            }
        }

        [Fact]
        public void 寫入儲存格後型別與值不變()
        {
            var workbook = new XSSFWorkbook();
            var row = workbook.CreateSheet("輸出").CreateRow(0);
            var style = workbook.CreateCellStyle();
            NpoiCell.CreateCell(row, 0, null, style);
            NpoiCell.CreateIntCell(row, 1, "12", style);
            NpoiCell.CreateIntCell(row, 2, "非數字", style);
            NpoiCell.CreateDoubleCell(row, 3, 1.25, style);
            NpoiCell.CreateDateTimeCell(row, 4, "2026/01/05", style);
            NpoiCell.CreateDateTimeCell(row, 5, "2026-01-05", style);
            NpoiCell.CreateIntCell(row, 6, (int?)null, style);

            using (var stream = Workbooks.ToStream(workbook))
            {
                var saved = new XSSFWorkbook(stream).GetSheet("輸出").GetRow(0);
                Assert.Equal(string.Empty, saved.GetCell(0).StringCellValue);
                Assert.Equal(12, saved.GetCell(1).NumericCellValue);
                Assert.Equal("非數字", saved.GetCell(2).StringCellValue);
                Assert.Equal(1.25, saved.GetCell(3).NumericCellValue);
                Assert.Equal(new DateTime(2026, 1, 5), saved.GetCell(4).DateCellValue);
                Assert.Equal("2026-01-05", saved.GetCell(5).StringCellValue);
                Assert.Equal(string.Empty, saved.GetCell(6).StringCellValue);
            }
        }

        [Fact]
        public void 欄寬套用固定值與上下限()
        {
            var sheet = new XSSFWorkbook().CreateSheet();
            Workbooks.Set(sheet, 0, 0, "A");
            Workbooks.Set(sheet, 0, 1, "A");
            Workbooks.Set(sheet, 0, 2, new string('寬', 400));

            sheet.AutoSizeColumns(3, new Dictionary<int, int> { [0] = 5000 }, minWidth: 12);

            Assert.Equal(5000, sheet.GetColumnWidth(0));
            Assert.Equal(12 * 256, sheet.GetColumnWidth(1));
            Assert.Equal(255 * 256, sheet.GetColumnWidth(2));
        }
    }
}
