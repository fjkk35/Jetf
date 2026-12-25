using NPOI.SS.UserModel;
using Service.Services.SjlBilling;
using Service.Services.SjlBilling.Domain;
using Service.Tests.Support;
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Service.Tests.Fees
{
    /// <summary>捷利帳單的計價：材積、重量、同日同地址最低收費與捷通擇大值。</summary>
    public class SjlBillingTests
    {
        [Theory]
        [InlineData("4", "0")]
        [InlineData("4.01", "20")]
        [InlineData("5", "20")]
        [InlineData("6.5", "60")]
        public void 超過四才每才加收二十元(string volume, string expected) =>
            Assert.Equal(decimal.Parse(expected), Target.Call<SjlBillingService>("CalculateExtraVolumeFee", decimal.Parse(volume)));

        [Theory]
        [InlineData("20", "0")]
        [InlineData("20.1", "5")]
        [InlineData("33", "65")]
        public void 超過二十公斤每公斤加收五元(string weight, string expected) =>
            Assert.Equal(decimal.Parse(expected), Target.Call<SjlBillingService>("CalculateOverweightFee", decimal.Parse(weight)));

        [Fact]
        public void 同日同地址未滿三百元時由第一筆承接最低收費()
        {
            var amounts = Charge("大榮", Row("A1", "地址一"), Row("A2", "地址一 "), Row("B1", "地址二", volume: 20m));

            Assert.Equal(new[] { ("A1", 300m), ("A2", 0m), ("B1", 375m) }, Order(amounts));
        }

        [Fact]
        public void 不同日期分開計算最低收費()
        {
            var nextDay = Row("A2", "地址一");
            nextDay.SignOutTime = nextDay.SignOutTime.Value.AddDays(1);

            Assert.Equal(new[] { ("A1", 300m), ("A2", 300m) }, Order(Charge("大榮", Row("A1", "地址一"), nextDay)));
        }

        /// <summary>重量計費：55 + 5 × 80 = 455，高於最低收費 300。大榮不比較重量。</summary>
        [Theory]
        [InlineData("捷通", 455)]
        [InlineData("捷穩通", 455)]
        [InlineData("大榮", 300)]
        public void 只有捷通系取材積與重量較高的金額(string company, int expected)
        {
            var row = Row("A1", "地址一", weight: 100m);
            row.TransName = company;

            Assert.Equal(expected, Charge(company, row)["A1"]);
        }

        [Fact]
        public void 查詢捷通包含捷穩通且派件公司以上傳資料優先()
        {
            var first = Row("A1", "地址一");
            first.TransName = "捷穩通";
            var second = Row("A2", "地址二");
            second.TransName = null;
            second.OTransName = "捷通";
            var other = Row("A3", "地址三");
            other.TransName = "大榮";
            other.OTransName = "捷通";

            Assert.Equal(new[] { "A1", "A2" }, Charge("捷通", first, second, other).Keys.OrderBy(key => key));
            Assert.Equal(new[] { "A1" }, Charge("捷穩通", first, second, other).Keys);
        }

        [Fact]
        public void 重複的運單只計價一次() => Assert.Single(Charge("大榮", Row("A1", "地址一"), Row("A1", "地址二")));

        [Theory]
        [InlineData(null, "2026-01-31", "大榮", "請完整輸入日期起、日期迄與派件公司")]
        [InlineData("x", "2026-01-31", "大榮", "日期起格式不正確")]
        [InlineData("2026-01-01", "x", "大榮", "日期迄格式不正確")]
        [InlineData("2026-02-01", "2026-01-31", "大榮", "日期起不可大於日期迄")]
        [InlineData("2026-01-01", "2026-01-31", "新竹", "派件公司僅支援大榮、捷通或捷穩通")]
        public void 查詢條件驗證(string start, string end, string company, string message)
        {
            var request = new SjlBillingQueryRequest { StartDate = start, EndDate = end, TransName = company };
            Assert.Equal(message, Assert.Throws<Exception>(() => Target.Call<SjlBillingService>("ValidateRequest", request)).Message);
        }

        [Fact]
        public void 查詢迄日包含當天()
        {
            var request = new SjlBillingQueryRequest { StartDate = "2026-01-01", EndDate = "2026-01-31", TransName = "大榮" };
            Assert.Equal(Tuple.Create(new DateTime(2026, 1, 1), new DateTime(2026, 2, 1)), Target.Call<SjlBillingService>("ValidateRequest", request));
        }

        [Theory]
        [InlineData("大榮", 16)]
        [InlineData("捷通", 21)]
        public void 匯出工作表依派件公司輸出欄位並加總運費(string company, int columns)
        {
            var row = Row("A1", "地址一");
            row.TransName = company;
            row.Tax1 = 100;
            var rows = Target.Call<SjlBillingService>("BuildExportRows", new List<SjlBillingQueryRowModel> { row }, company);

            var workbook = (IWorkbook)Target.Call<SjlBillingService>("CreateWorkbook", rows, company);

            Assert.Equal(new[] { "明細", "稅金", "彙總" }, Enumerable.Range(0, 3).Select(workbook.GetSheetName));
            Assert.Equal(columns, workbook.GetSheet("明細").GetRow(0).LastCellNum);
            Assert.Equal("[彙總]\n1: \"日期\" | \"運費\"\n2: \"2026/01/05\" | 300\n3: \"合計\" | 300\n", Dump.Sheet(workbook.GetSheet("彙總")));
        }

        private static SjlBillingQueryRowModel Row(string serial, string address, decimal volume = 1m, decimal weight = 1m) => new SjlBillingQueryRowModel
        {
            JetfSerial = serial, ImporterAddr = address, Volume = volume, Gw = weight, TransName = "大榮", SignOutTime = new DateTime(2026, 1, 5, 9, 0, 0)
        };

        private static Dictionary<string, decimal> Charge(string company, params SjlBillingQueryRowModel[] rows)
        {
            var result = (IEnumerable<SjlBillingExportRowModel>)Target.Call<SjlBillingService>("BuildExportRows", rows.ToList(), company);
            return result.ToDictionary(row => row.JetfSerial, row => row.ChargeAmount);
        }

        private static (string, decimal)[] Order(Dictionary<string, decimal> amounts) =>
            amounts.OrderBy(item => item.Key, StringComparer.Ordinal).Select(item => (item.Key, item.Value)).ToArray();
    }
}
