using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using Service.Services.FlightArrivalUpload;
using Service.Services.FlightArrivalUpload.Domain;
using Service.Tests.Support;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace Service.Tests.Uploads
{
    /// <summary>班機到達上傳檔的固定欄位解析。</summary>
    public class FlightArrivalUploadTests
    {
        private static readonly DateTime Today = new DateTime(2026, 1, 5);

        [Fact]
        public void 解析A03袋數與B6F處理紀錄()
        {
            var workbook = Template(out var a03, out var b6f);
            SetRow(a03, 1, (3, "M1"), (4, "B1"), (10, "0H4AAA,0H4BBB"));
            SetRow(a03, 2, (3, "M2"), (4, "B2"), (10, "0H4AAA"));
            SetRow(b6f, 1, (3, "倉"), (4, "菜鳥國際"), (5, "R1"), (6, "M1"), (7, "T1"), (17, "已挪至新表"), (22, "0H4NEW"), (23, "公司名義清關(中匯)"));
            SetRow(b6f, 2, (4, "其他客戶"), (5, "R2"), (6, "M1"), (7, "T2"), (23, "公司名義清關(捷豐)"));
            SetRow(b6f, 3, (4, "其他客戶"), (5, "R3"), (6, "M1"), (7, "t2"), (23, "公司名義清關(捷豐)"));

            var data = FlightArrivalUploadService.ReadWorkbook(workbook, Today);

            Assert.Equal(new[] { "A03", "A03", "B6F", "B6F", "B6F" }, data.ClearanceRows.Select(row => row.Remark));
            Assert.Equal(new[] { "2", "" }, data.ClearanceRows.Take(2).Select(row => row.BagCount));
            Assert.Equal(new[]
            {
                ("T1", 5, "菜鳥公司名義收單-1/5"),
                ("T1", 4, "已拆袋，新袋號:0H4NEW"),
                ("T1", 6, "待退運"),
                ("T2", 3, "公司名義收-1/5")
            }, data.Processes.Select(row => (row.DlvInv, row.ProcessType, row.Remark)));
        }

        [Theory]
        [InlineData("ABC公司", "ａｂｃ公司  ")]
        [InlineData("カナ", "かな\u3000")]
        [InlineData("", null)]
        public void 名稱比對忽略大小寫全半形與尾端空白(string left, string right)
        {
            var comparer = new FlightArrivalUploadNameComparer();
            Assert.True(comparer.Equals(left, right));
            Assert.Equal(comparer.GetHashCode(left), comparer.GetHashCode(right));
            Assert.False(comparer.Equals(left, "其他公司"));
        }

        [Fact]
        public void 解析班機派件工作表的日期()
        {
            var workbook = Template(out _, out _);
            var sheet = workbook.CreateSheet("班機");
            SetRow(sheet, 0, (1, "Lm"), (2, "CC Agent"));
            SetRow(sheet, 1, (1, "HCT"), (2, "C1"), (6, "M1"), (23, new DateTime(2026, 1, 4, 8, 30, 0)), (87, "2026/1/5 10:00"), (88, 12));

            var row = Assert.Single(FlightArrivalUploadService.ReadWorkbook(workbook, Today).ArrivalRows);

            Assert.Equal(("01", "HCT", "C1", "M1"), (row.Month, row.TransNo, row.CustId, row.MainNumber));
            Assert.Equal("2026-01-04 08:30:00", row.ArriveDate1);
            Assert.Equal(("2026/1/5 10:00", "12"), (row.TransDate1, row.TransCount1));
        }

        [Theory]
        [InlineData("A03", "上傳檔案無頁籤[B6F]，請確認")]
        [InlineData("B6F", "上傳檔案無頁籤[A03]，請確認")]
        public void 缺少必要工作表(string existingSheet, string message)
        {
            var workbook = new XSSFWorkbook();
            workbook.CreateSheet(existingSheet);
            Assert.Equal(message, Assert.Throws<InvalidDataException>(() => FlightArrivalUploadService.ReadWorkbook(workbook, Today)).Message);
        }

        [Fact]
        public void 日期錯誤時回報欄位編號()
        {
            var row = new FlightArrivalUploadArrivalModel { ArriveDate2 = "2026-01-05", TransDate3 = " 錯誤日期 " };

            Assert.Equal("派件公司送達時間3：錯誤日期錯誤", FlightArrivalUploadService.ValidateArrivalDates(new List<FlightArrivalUploadArrivalModel> { row }));
            row.TransDate3 = string.Empty;
            Assert.Null(FlightArrivalUploadService.ValidateArrivalDates(new List<FlightArrivalUploadArrivalModel> { row }));
        }

        private static XSSFWorkbook Template(out ISheet a03, out ISheet b6f)
        {
            var workbook = new XSSFWorkbook();
            a03 = workbook.CreateSheet("A03");
            SetRow(a03, 0, (3, "主號"), (4, "袋號"));
            b6f = workbook.CreateSheet("B6F");
            SetRow(b6f, 0, (5, "報單號碼"), (6, "主提單號碼"));
            return workbook;
        }

        private static void SetRow(ISheet sheet, int rowIndex, params (int Column, object Value)[] cells)
        {
            foreach (var cell in cells) Workbooks.Set(sheet, rowIndex, cell.Column, cell.Value);
        }
    }
}
