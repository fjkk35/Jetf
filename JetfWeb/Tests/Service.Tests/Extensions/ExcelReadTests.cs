using NPOI.HSSF.UserModel;
using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using Service.Extensions;
using Service.Models.ShortOverUnload;
using Service.Services.ShortOverUnload;
using Service.Tests.Support;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace Service.Tests.Extensions
{
    /// <summary>上傳 Excel 時，各種格式的儲存格讀到的內容，以及多人同時讀取時不互相影響。</summary>
    public class ExcelReadTests
    {
        private static readonly string[] Formats =
        {
            "General", "@", "0", "0.00", "#,##0", "#,##0.00", "00000000", "000-00000000", "0.###", "#.##", "0%", "0.00%", "0.00E+00", "#,##0;[Red]-#,##0", "\"第\"0", "[Red]0",
            "yyyy/mm/dd", "yyyy-mm-dd hh:mm:ss", "yyyy\\-mm\\-dd;@", "m/d/yy", "h:mm", "[h]:mm", "yyyy\"年\"m\"月\"d\"日\"", "[$-404]e/m/d", "[$-404]yyyy/m/d", "[Red]yyyy/m/d"
        };

        private static readonly double[] Values = { 0, 1, -120, 12.5, 0.125, 50.4, 1233.9999999999998, 0.1 + 0.2, 1.0 / 3, 1234.5678901234, 46027, 46027.5, 7412345678, 16012345678, 123456789012, 123456789012345 };

        /// <summary>每種格式與數值讀到的內容；修改讀取方式時用來確認結果不變。</summary>
        [Fact]
        public void 各種格式讀到的內容不變()
        {
            var text = new StringBuilder();
            foreach (var xlsx in new[] { false, true })
            {
                foreach (var format in Formats)
                {
                    // 日期格式只放 Excel 可以表示成日期的數字。
                    var values = format.Any(character => "ymdh".Contains(character)) ? Values.Where(value => value >= 0 && value < 100000).ToArray() : Values;
                    var row = Row(xlsx, format, values);
                    text.Append($"{(xlsx ? "xlsx" : "xls")} {format}: {string.Join(" | ", values.Select((_, index) => row.GetCellData(index)))}\n");
                }
            }

            Snapshot.Match("excel-read.txt", text.ToString(), Folder());
        }

        /// <summary>貨號或提單號在 Excel 存成數字時，不可變成 1.23457E+11。</summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void 十二位以上的號碼讀到完整數字(bool xlsx)
        {
            var row = Row(xlsx, "General", 123456789012, 123456789012345);

            Assert.Equal("123456789012", row.GetCellData(0));
            Assert.Equal("123456789012345", row.GetCell(1).ToCellText());
            var item = Assert.Single(ReadShortOverUnload(xlsx, new object[] { 123456789012, 987654321098, 3, 2 }));
            Assert.Equal(("123456789012", "987654321098", 3, 2), (item.MainNumber, item.BlNo, item.DeclaredQuantity, item.ActualQuantity));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void 短溢卸讀取文字數字與各種格式(bool xlsx)
        {
            var items = ReadShortOverUnload(xlsx, new object[] { " M1 ", "B1", 10, 8 }, new object[] { 16012345678, 7412345678, "5", null }, new object[] { "M3", new DateTime(2026, 1, 5), 1, 1 }, new object[] { 12.5, "B4", 0, 0 });

            Assert.Equal(new[] { ("M1", "B1", 10, 8), ("16012345678", "7412345678", 5, 0), ("M3", "2026/01/05", 1, 1), ("12.5", "B4", 0, 0) },
                items.Select(item => (item.MainNumber, item.BlNo, item.DeclaredQuantity, item.ActualQuantity)));
        }

        /// <summary>有自訂格式或公式的提單號，讀到的是 Excel 顯示的內容。</summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void 短溢卸讀取公式與補零格式(bool xlsx)
        {
            var workbook = ShortOverUnloadBook(xlsx, new object[] { "M1", 123, 1, 1 }, new object[] { "M2", "B2", 1, 1 });
            var sheet = workbook.GetSheetAt(0);
            var style = workbook.CreateCellStyle();
            style.DataFormat = workbook.CreateDataFormat().GetFormat("00000000");
            sheet.GetRow(1).GetCell(1).CellStyle = style;
            sheet.GetRow(2).GetCell(0).SetCellFormula("\"M\"&(1+1)");
            sheet.GetRow(2).GetCell(1).SetCellFormula("100+23");

            Assert.Equal(new[] { ("M1", "00000123"), ("M2", "123") }, ReadShortOverUnload(workbook).Select(item => (item.MainNumber, item.BlNo)));
        }

        /// <summary>
        /// NPOI 2.5.6 判斷日期時使用全站共用的暫存。多人同時上傳，或有人正在匯出時，都不可讀到錯誤的內容。
        /// </summary>
        [Fact]
        public void 多人同時讀取時內容不互相影響()
        {
            var wrong = 0;
            var firstError = "";
            using (var stop = new CancellationTokenSource(TimeSpan.FromSeconds(2)))
            {
                Parallel.For(0, 8, new ParallelOptions { MaxDegreeOfParallelism = 8 }, worker =>
                {
                    var xlsx = worker % 2 == 0;
                    var numbers = Row(xlsx, "General", 200, 12.5, 7412345678);
                    var amounts = Row(xlsx, "#,##0", 1500);
                    var dates = Row(xlsx, worker < 4 ? "yyyy/mm/dd" : "yyyy-mm-dd hh:mm:ss", 46027);
                    var upload = Workbooks.ToStream(ShortOverUnloadBook(xlsx, new object[] { 16012345678, "B1", 10, 8 })).ToArray();
                    while (!stop.IsCancellationRequested)
                    {
                        try
                        {
                            // 模擬匯出時的自動欄寬，會改到 NPOI 共用的暫存。
                            if (worker == 0) dates.Sheet.AutoSizeColumn(0);
                            for (var index = 0; index < 200; index++)
                            {
                                Check("200|12.5|7412345678", $"{numbers.GetCellData(0)}|{numbers.GetCellData(1)}|{numbers.GetCell(2).ToCellText()}");
                                Check(xlsx ? "1500" : "1,500", amounts.GetCellData(0));
                                Check("2026-01-05 00:00:00", dates.GetCellData(0));
                            }

                            var item = Private.Call<List<ShortOverUnloadRow>>(typeof(ShortOverUnloadService), "ReadExcel", new MemoryStream(upload)).Single();
                            Check("16012345678|B1|10|8", $"{item.MainNumber}|{item.BlNo}|{item.DeclaredQuantity}|{item.ActualQuantity}");
                        }
                        catch (Exception ex)
                        {
                            Check("沒有例外", ex.ToString());
                        }
                    }
                });
            }

            Assert.True(wrong == 0, $"讀錯 {wrong} 次，例如：{firstError}");

            void Check(string expected, string actual)
            {
                if (expected == actual) return;
                if (Interlocked.Increment(ref wrong) == 1) firstError = $"應為 {expected}，讀到 {actual}";
            }
        }

        private static IRow Row(bool xlsx, string format, params double[] values)
        {
            IWorkbook workbook = xlsx ? new XSSFWorkbook() : new HSSFWorkbook();
            var style = workbook.CreateCellStyle();
            style.DataFormat = workbook.CreateDataFormat().GetFormat(format);
            var row = workbook.CreateSheet("資料").CreateRow(0);
            for (var index = 0; index < values.Length; index++)
            {
                var cell = row.CreateCell(index);
                cell.SetCellValue(values[index]);
                cell.CellStyle = style;
            }

            return row;
        }

        private static IWorkbook ShortOverUnloadBook(bool xlsx, params object[][] rows)
        {
            var all = rows.Prepend(new object[] { "主提單號碼", "分提單號碼", "申報", "實到" }).ToArray();
            return WorkbookFactory.Create(xlsx ? Workbooks.Xlsx("資料", all) : Workbooks.Xls("資料", all));
        }

        private static List<ShortOverUnloadRow> ReadShortOverUnload(bool xlsx, params object[][] rows) => ReadShortOverUnload(ShortOverUnloadBook(xlsx, rows));

        private static List<ShortOverUnloadRow> ReadShortOverUnload(IWorkbook workbook)
            => Private.Call<List<ShortOverUnloadRow>>(typeof(ShortOverUnloadService), "ReadExcel", Workbooks.ToStream(workbook));

        private static string Folder([CallerFilePath] string path = "") => Path.GetDirectoryName(path);
    }
}
