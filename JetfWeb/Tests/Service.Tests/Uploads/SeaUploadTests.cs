using NPOI.XSSF.UserModel;
using Service.EnumTax;
using Service.Models.CainiaoHiLifeTax;
using Service.Services.CainiaoHiLifeTax;
using Service.Services.SeaShenzhenOriginal;
using Service.Services.SeaShenzhenOriginal.Domain;
using Service.Services.SeaTaxUpload;
using Service.Services.SeaTransRecord;
using Service.Services.SeaUnboxingRecord;
using Service.Services.SjlBatchImport;
using Service.Services.SjlBatchImport.Domain;
using Service.Tests.Support;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Xunit;

namespace Service.Tests.Uploads
{
    /// <summary>海運相關上傳檔：新遞託運資料、捷利託運資料、拆櫃紀錄、郵聯稅單與客服回覆。</summary>
    public sealed class SeaUploadTests : IDisposable
    {
        private static readonly string[] ShenzhenHeaders =
        {
            "報關號碼", "提單號碼", "訂單編號", "託運單號(條碼號)", "廠商交易時間", "寄件通路", "*收件人姓名", "收件門市代碼/地址(含配送備註)", "*收件人手機/電話",
            "商品名稱", "*代收金額", "數量", "材積", "重量", "備註", "認領人", "稅金支付方式", "主提單號碼", "報關行"
        };

        private static readonly string[] SjlHeaders = { "運送編號", "單據編號", "編號", "收件人", "派送日", "其他費用", "代收", "地址", "品名", "件數", "材積", "重量", "收件人電話" };

        private readonly TemporaryDirectory _directory = new TemporaryDirectory();

        [Fact]
        public void 新遞託運資料讀取日期金額與數量()
        {
            var values = Shenzhen("S1");
            values["廠商交易時間"] = new DateTime(2026, 1, 2);
            values["*代收金額"] = "1,200";
            values["數量"] = "2.0";

            var row = Assert.Single(ReadShenzhen(values));

            Assert.Equal((2, "S1", new DateTime(2026, 1, 2), 1200, 2, 3m, 1.5m), (row.RowNo, row.JetfSerial, row.TransTime, row.Cc, row.Quantity, row.Volume, row.Gw));
        }

        [Theory]
        [InlineData("1.239", "1.23")]
        [InlineData("1.235", "1.23")]
        [InlineData("2.999", "2.99")]
        [InlineData("1.5", "1.5")]
        [InlineData("1,000.129", "1000.12")]
        public void 新遞託運資料的材積與重量保留兩位小數且不進位(string text, string expected)
        {
            var values = Shenzhen("S1");
            values["材積"] = text;
            values["重量"] = text;

            var row = Assert.Single(ReadShenzhen(values));

            Assert.Equal((decimal.Parse(expected), decimal.Parse(expected)), (row.Volume, row.Gw));
        }

        [Fact]
        public void 新遞託運資料正確時轉換稅金支付方式與報關行()
        {
            var values = Shenzhen("S1");
            values["稅金支付方式"] = "xd";

            var row = Assert.Single(ValidateShenzhen(ReadShenzhen(values)));

            Assert.Equal(("成功", "XD", (SeaShenzhenTaxDataType?)SeaShenzhenTaxDataType.Jetf), (row.UploadStatus, row.TaxPayment, row.DataType));
        }

        [Theory]
        [InlineData("託運單號(條碼號)", null, "必填")]
        [InlineData("*收件人姓名", null, "必填")]
        [InlineData("*收件人手機/電話", null, "必填")]
        [InlineData("*代收金額", null, "必填")]
        [InlineData("*代收金額", "1.5", "格式錯誤")]
        [InlineData("廠商交易時間", "不是日期", "格式錯誤")]
        [InlineData("數量", "x", "格式錯誤")]
        [InlineData("材積", null, "必填")]
        [InlineData("重量", "x", "必填")]
        [InlineData("寄件通路", "黑貓", "僅支援新竹")]
        [InlineData("稅金支付方式", "N", "僅支援 XD 或 C")]
        [InlineData("報關行", "不存在", "僅支援")]
        public void 新遞託運資料的欄位驗證(string field, string value, string reason)
        {
            var values = Shenzhen("S1");
            values[field] = value;

            var row = Assert.Single(ValidateShenzhen(ReadShenzhen(values)));

            Assert.Equal("失敗", row.UploadStatus);
            Assert.Contains(field, row.FailFieldName);
            Assert.Contains(reason, row.FailReason);
        }

        [Fact]
        public void 新遞託運資料檔案內單號重複()
        {
            var rows = ValidateShenzhen(ReadShenzhen(Shenzhen("s1"), Shenzhen("S1"), Shenzhen("S2")));
            Assert.Equal(new[] { "失敗", "失敗", "成功" }, rows.Select(row => row.UploadStatus));
            Assert.Contains("Excel 內資料重複", rows[0].FailReason);
        }

        [Theory]
        [InlineData("1", "5")]
        [InlineData("2", "20")]
        [InlineData("5", "40")]
        [InlineData("6", "60")]
        public void 新遞派送重量由材積換算且一才與五才有特例(string volume, string expected) =>
            Assert.Equal(decimal.Parse(expected), Target.Call<SeaShenzhenOriginalService>("CalculateDlvGw", decimal.Parse(volume)));

        [Fact]
        public void 捷利託運資料的格式與跨檔重複()
        {
            var values = SjlHeaders.ToDictionary(header => header, header => (object)null);
            values["運送編號"] = "A1";
            values["單據編號"] = "B1";
            values["材積"] = "x";
            values["重量"] = "1,000.5";
            var service = Target.Create(typeof(SjlBatchImportService));
            var path = Workbooks.Save(_directory, SjlHeaders, values.Values.ToArray());
            var rows = new[] { "1.xlsx", "2.xlsx" }.SelectMany(name => (List<SjlShippingDataUploadModel>)Target.Call(service, "ReadExcelFile", path, name)).ToList();

            Target.Call(service, "ValidateUploadRows", rows);

            Assert.Equal(1000.5m, rows[0].Gw);
            Assert.All(rows, row => Assert.Equal("失敗", row.UploadStatus));
            Assert.Contains("本次上傳檔案內資料重複（1.xlsx 第2列、2.xlsx 第2列）", rows[0].FailReason);
            Assert.Contains("材積", rows[0].FailFieldName);
        }

        [Theory]
        [InlineData(typeof(SjlBatchImportService))]
        [InlineData(typeof(SeaShenzhenOriginalService))]
        public void 欄位不完整時列出需要的欄位(Type service)
        {
            var sheet = new XSSFWorkbook().CreateSheet();
            Workbooks.Set(sheet, 0, 0, "重量");
            Assert.StartsWith("Excel 欄位格式不正確，需包含欄位：", Assert.Throws<Exception>(() => Target.Call(Target.Create(service), "GetHeaderMap", sheet, null)).Message);
        }

        [Fact]
        public void 拆櫃紀錄三個頁籤的必填與日期錯誤()
        {
            var service = Target.Create(typeof(SeaUnboxingRecordService));
            var workbook = new XSSFWorkbook();
            (int Count, List<string> Errors) Read(string method, params object[][] rows)
            {
                var sheet = workbook.CreateSheet();
                for (var row = 0; row < rows.Length; row++)
                    for (var column = 0; column < rows[row].Length; column++)
                        if (rows[row][column] != null) Workbooks.Set(sheet, row, column, rows[row][column]);
                var errors = new List<string>();
                return (((ICollection)Target.Call(service, method, sheet, errors)).Count, errors);
            }

            var unboxing = Read("ReadSeaUnboxingRecordSheet", new object[] { "主號", "拆櫃日期" }, new object[] { "M1", "2026-01-02" }, new object[] { "M2", null }, new object[] { "M3", "日期錯誤" });
            var site = Read("ReadSeaSiteCargoSheet", new object[] { "現場通知日期", "倉儲" }, new object[] { "2026-01-02", "A", "M1", "B1" }, new object[] { "2026-01-02", "A", "M1", null, "J1" });
            var shortage = Read("ReadSeaShortCargoSheet", new object[] { "倉儲", "主號", "分號" }, new object[] { "A", "M1", "B1", "2026-01-02" }, new object[] { null, "M1", "B1", null });

            Assert.Equal((2, 1, 1), (unboxing.Count, site.Count, shortage.Count));
            Assert.Equal(2, unboxing.Errors.Count);
            Assert.Contains("分號", Assert.Single(site.Errors));
            Assert.Contains("開立短到單日期", Assert.Single(shortage.Errors));
        }

        [Fact]
        public void 拆櫃紀錄缺少頁籤時指出名稱()
        {
            Assert.Equal("上傳失敗：找不到頁籤【短到】",
                Assert.Throws<Exception>(() => Private.Call(typeof(SeaUnboxingRecordService), "GetRequiredSheet", new XSSFWorkbook(), "短到")).Message);
        }

        [Fact]
        public void 郵聯稅單從表頭後讀取且略過缺少稅額的列()
        {
            object[] Row(string blNo, string tax) => new object[] { null, "M1", blNo, "CLR1", "簡易", null, "TAX1", "ID1", "PAYER", null, null, null, tax };
            var path = Workbooks.Save(_directory, Row("B0", "1"), new object[] { null, null, null, "報單號碼" }, Row("B1", "100"), Row("B2", null));

            var row = Assert.Single((IEnumerable<SeaTaxUploadExcelRow>)Target.Call<SeaTaxUploadService>("ReadExcelIpost", path));

            Assert.Equal(("M1", "B1", "CLR1", "TAX1", "100"), (row.MainNumber, row.BlNo, row.ClearanceNumber, row.TaxNumber, row.Tax));
        }

        [Fact]
        public void 客服回覆檔只讀表頭之後的資料()
        {
            var header = Enumerable.Repeat((object)"x", 32).ToArray();
            (header[0], header[1], header[23]) = ("航班主號", "分提單號碼", "是否需更新預委");
            var data = Enumerable.Range(0, 32).Select(index => (object)$"C{index}").ToArray();
            data[24] = new DateTime(2026, 1, 2);

            var row = Assert.Single(((SeaTransRecordService)Target.Create(typeof(SeaTransRecordService))).ReadExcel(Workbooks.Save(_directory, data, header, data)));

            Assert.Equal(("C0", "C1", "C23", new DateTime(2026, 1, 2), "C25", "C31"),
                (row.MainNumber, row.BagNumber, row.IsUpdateApproval, row.ServiceDate, row.CorrectImporterName, row.ProcessRemark));
        }

        [Fact]
        public void 萊爾富稅金文字檔以逗號分隔()
        {
            var path = _directory.Combine("tax.txt");
            File.WriteAllText(path, "1,D1,100\r\n2,D2,200", Encoding.UTF8);

            Assert.Equal(new[] { ("1", "D1", "100"), ("2", "D2", "200") },
                ((List<CainiaoHiLifeTaxModel>)Target.Call<CainiaoHiLifeTaxService>("ReadTxt", path)).Select(row => (row.Seq, row.DlvInv, row.Tax)));
        }

        public void Dispose() => _directory.Dispose();

        private static Dictionary<string, object> Shenzhen(string serial)
        {
            var values = ShenzhenHeaders.ToDictionary(header => header, header => (object)null);
            foreach (var (field, value) in new[]
            {
                ("託運單號(條碼號)", serial), ("*收件人姓名", "收件人"), ("*收件人手機/電話", "電話"), ("*代收金額", "100"), ("數量", "1"),
                ("材積", "3"), ("重量", "1.5"), ("寄件通路", "新竹"), ("稅金支付方式", "C"), ("報關行", global::Service.Extensions.ConvertToEnumExtensions.ToDescription(SeaShenzhenTaxDataType.Jetf))
            }) values[field] = value;
            return values;
        }

        private List<SeaShenzhenOriginalUploadRow> ReadShenzhen(params Dictionary<string, object>[] rows) =>
            (List<SeaShenzhenOriginalUploadRow>)Target.Call<SeaShenzhenOriginalService>("ReadExcelFile",
                Workbooks.Save(_directory, new object[][] { ShenzhenHeaders }.Concat(rows.Select(row => row.Values.ToArray())).ToArray()));

        private static List<SeaShenzhenOriginalUploadRow> ValidateShenzhen(List<SeaShenzhenOriginalUploadRow> rows)
        {
            Target.Call<SeaShenzhenOriginalService>("ValidateUploadRows", rows);
            return rows;
        }
    }
}
