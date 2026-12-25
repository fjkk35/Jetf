using Service.Services.ReconciliationAir;
using Service.Services.ReconciliationAir.Domain;
using Service.Services.SeaTaxGUpload;
using Service.Tests.Support;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Service.EnumTax;
using Service.Models;
using Service.Services.SeaTaxUpload;
using Xunit;

namespace Service.Tests.Uploads
{
    /// <summary>海運 G 類稅金與空快代收銷帳的檔案解析。檔案由測試產生，不連線到華儲或遠雄網站。</summary>
    public class TaxUploadTests
    {
        [Theory]
        [InlineData("tpct0102.xlsx", ".xlsx", SeaTaxType.TPCT, "")]
        [InlineData("鼎泰0102.xlsx", ".xlsx", SeaTaxType.DTKL, "")]
        [InlineData("台中港0102.xlsx", ".xlsx", SeaTaxType.JSTC, "")]
        [InlineData("tpct0102.xls", ".xls", SeaTaxType.TPCT, "海運-[台北貨櫃]副檔名需為xlsx")]
        [InlineData("萬海0102.xlsx", ".xlsx", SeaTaxType.TPCT, "海運-[台北貨櫃]檔名不包含tpct或TPCT，請確認")]
        [InlineData("港務0103.xlsx", ".xlsx", SeaTaxType.TIPC, "海運-檔名日期需和上傳日期相同")]
        public void 海運稅金檔名規則(string fileName, string fileType, SeaTaxType taxType, string expected)
        {
            var result = (ResponseModel)Target.Call<SeaTaxUploadService>("ValidateFile", fileName, fileType, taxType, "20260102");

            Assert.Equal((expected.Length == 0 ? Status.success : Status.error, expected), (result.status, result.msg ?? ""));
        }

        [Fact]
        public void 每種海運稅金類型都有檔名規則() =>
            Assert.All(Enum.GetValues(typeof(SeaTaxType)).Cast<SeaTaxType>(), type => Target.Call<SeaTaxUploadService>("ValidateFile", "x", ".xlsx", type, "20260102"));

        private static readonly object[] SeaHeaders =
        {
            "倉儲", "分提單號", "派送單號", "稅金", "報關費", "到付款", "代收手續", "稅金類別", "客戶名", "客戶"
        };

        [Fact]
        public void 海運G類依稅金類別計算代收()
        {
            var rows = ReadSea(
                new object[] { "G類", "T1", "D1", 1000, 200, 300, 30, "C", "甲", "客戶A" },
                new object[] { "TIPC", "T2", "D2", "1,000", 200, 300, 30, "N", "乙", "客戶B" });

            Assert.Equal(new[] { "TPCT", "TIPC" }, rows.Select(row => row.Source));
            Assert.Equal(new[] { 330, 1530 }, rows.Select(row => row.ToDlvCod));
            Assert.Equal(new[] { 0, 1000 }, rows.Select(row => row.TransCod));
            Assert.Equal(new int?[] { 1200, null }, rows.Select(row => row.CustomerCod));
            Assert.Equal(new int?[] { 1000, null }, rows.Select(row => row.CustomerTax));
        }

        [Fact]
        public void 海運G類金額不可有小數()
        {
            var error = Assert.Throws<InvalidDataException>(() => ReadSea(new object[] { "G類", "T1", "D1", 10.5, 0, 0, 0, "C", "甲", "客戶A" }));
            Assert.Equal("第 2 列「稅金」必須是整數", error.Message);
        }

        [Fact]
        public void 海運G類檢查必填與重複派送單號()
        {
            var missing = ReadSea(new object[] { "G類", "", "D1", 0, 0, 0, 0, "C", "甲", "" });
            var duplicate = ReadSea(new object[] { "G類", "T1", "D1", 0, 0, 0, 0, "C", "甲", "A" }, new object[] { "G類", "T2", "D1", 0, 0, 0, 0, "C", "甲", "A" });

            Assert.Equal("第 2 列必填欄位不可空白：分提單號、客戶", ValidateSea(missing));
            Assert.Equal("派送單號重複：D1", ValidateSea(duplicate));
            Assert.Equal("上傳檔案筆數：0", ValidateSea(new List<SeaTaxGUploadRow>()));
        }

        [Theory]
        [InlineData(".xls")]
        [InlineData(".xlsx")]
        public void 遠雄Excel依項目加總進口稅與營業稅(string extension)
        {
            using (var directory = new TemporaryDirectory())
            {
                var path = directory.Combine($"upload{extension}");
                var rows = new[]
                {
                    new object[] { "標題" },
                    new object[] { "主號", "分號", "營業稅基", "稅費金額", "稅費項目一", "單項稅費金額一", "稅費項目二", "單項稅費金額二", "稅費項目三", "單項稅費金額三" },
                    new object[] { "M1", "H1", 5000, 350, "進口稅", 100, "營業稅", 200, "進口稅", 50 }
                };
                using (var source = extension == ".xls" ? Workbooks.Xls("資料", rows) : Workbooks.Xlsx("資料", rows))
                    File.WriteAllBytes(path, source.ToArray());

                var row = Assert.Single(ReadAir(path, "FTZ"));

                Assert.Equal((5000, 350, 150, 200, string.Empty), (row.TaxBase, row.Tax, row.ImportTax, row.BusinessTax, row.FailReason));
            }
        }

        [Theory]
        [InlineData("utf-8")]
        [InlineData("utf-16")]
        public void 華儲CSV移除單引號並回報格式錯誤(string encoding)
        {
            const string csv = "主號,分號,納稅義務人統一編號,稅費金額,稅費項目一,單項稅費金額一\r\n'M1,'H1,'12345678,abc,B40-營業稅,90\r\n";
            using (var directory = new TemporaryDirectory())
            {
                var path = directory.Combine("upload.csv");
                File.WriteAllText(path, csv, Encoding.GetEncoding(encoding));

                var row = Assert.Single(ReadAir(path, "TACT"));

                Assert.Equal(("M1", "H1", "12345678"), (row.MainNumber, row.TrackingNo, row.TaxRecId));
                Assert.Equal(90, row.BusinessTax);
                Assert.Null(row.ImportTax);
                Assert.Equal("稅費金額格式錯誤", row.FailReason);
            }
        }

        [Theory]
        [InlineData("TACT", "upload.xlsx", "TACT-華儲上傳檔案副檔名需為 csv")]
        [InlineData("FTZ", "upload.csv", "FTZ-遠雄上傳檔案副檔名需為 xls 或 xlsx")]
        [InlineData("其他", "upload.csv", "資料來源需為 FTZ 或 TACT")]
        public void 空快來源與副檔名必須相符(string type, string fileName, string message)
            => Assert.Equal(message, Assert.Throws<InvalidOperationException>(() => ReadAir(fileName, type)).Message);

        private static List<SeaTaxGUploadRow> ReadSea(params object[][] rows)
        {
            var stream = Workbooks.Xlsx("資料", new[] { SeaHeaders }.Concat(rows).ToArray());
            return Private.Call<List<SeaTaxGUploadRow>>(typeof(SeaTaxGUploadService), "ReadUploadRows", stream);
        }

        private static string ValidateSea(List<SeaTaxGUploadRow> rows)
            => Assert.Throws<InvalidDataException>(() => Private.Call(typeof(SeaTaxGUploadService), "ValidateRows", rows)).Message;

        private static List<ReconciliationAirUploadRow> ReadAir(string path, string type)
        {
            var rows = Private.Call<List<ReconciliationAirUploadRow>>(typeof(ReconciliationAirService), "ReadUploadFile", path, type);
            Private.Call(typeof(ReconciliationAirService), "ValidateRows", rows);
            return rows;
        }
    }
}
