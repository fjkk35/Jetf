using Service.EnumTax;
using Service.Extensions;
using Service.Services.AirMainComparison;
using Service.Services.DownloadEtlNew;
using Service.Services.SeaShenzhenOriginal;
using Service.Services.SeaTaxUpload;
using Service.Tests.Support;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Xunit;

namespace Service.Tests.Extensions
{
    /// <summary>文字、數字、日期與列舉轉換規則。</summary>
    public class ConversionTests
    {
        [Theory]
        [InlineData("123", 123)]
        [InlineData(" 45 ", 45)]
        [InlineData("-7", -7)]
        [InlineData("1,234", 0)]
        [InlineData("12.5", 0)]
        [InlineData("", 0)]
        [InlineData(null, 0)]
        public void 文字轉整數失敗時為零(string value, int expected) => Assert.Equal(expected, value.ToInt());

        [Theory]
        [InlineData("1,234", 1234)]
        [InlineData(" 12 ", 12)]
        [InlineData("2.5", 2)]
        [InlineData("3.5", 4)]
        [InlineData("2.51", 3)]
        [InlineData("abc", 0)]
        [InlineData(null, 0)]
        public void 空運主號數值採銀行家捨入(string value, int expected) => Assert.Equal(expected, AirMainValueParser.ParseInt(value));

        [Theory]
        [InlineData("1,234.9", 1234)]
        [InlineData("-3.9", -3)]
        [InlineData("1e3", 1000)]
        public void 海運稅金金額直接捨去小數(string value, int expected)
            => Assert.Equal(expected, Private.Call<int?>(typeof(SeaTaxUploadService), "ParseNullableInt", value));

        [Theory]
        [InlineData("", 0)]
        [InlineData("1,200", 1200)]
        [InlineData("1200.00", 1200)]
        public void 新遞手動金額可接受的格式(string value, int expected)
            => Assert.Equal(expected, Private.Call<int?>(typeof(SeaShenzhenFeeManualToDlvCodService), "ParseAmount", value));

        [Theory]
        [InlineData("12.5")]
        [InlineData("abc")]
        [InlineData("99999999999")]
        public void 新遞手動金額不接受小數文字與溢位(string value)
            => Assert.Null(Private.Call<int?>(typeof(SeaShenzhenFeeManualToDlvCodService), "ParseAmount", value));

        [Theory]
        [InlineData("2026/1/5", "20260105")]
        [InlineData("2026-01-05", "20260105")]
        [InlineData("20260105", "20260105")]
        [InlineData("  ", null)]
        public void 新遞資料日期統一為八碼(string value, string expected)
            => Assert.Equal(expected, Private.Call<string>(typeof(SeaShenzhenFeeQueryService), "NormalizeDataDate", value));

        [Fact]
        public void 新遞資料日期格式錯誤時拋出例外()
        {
            var error = Assert.Throws<Exception>(() => Private.Call(typeof(SeaShenzhenFeeQueryService), "NormalizeDataDate", "不是日期"));
            Assert.Equal("日期格式錯誤", error.Message);
        }

        [Fact]
        public void 日期需完全符合指定格式()
        {
            Assert.Equal(new DateTime(2026, 2, 28), "20260228".ToDateTime("yyyyMMdd"));
            Assert.Null("20260229".ToDateTime("yyyyMMdd"));
            Assert.Null("2026-02-28".ToDateTime("yyyyMMdd"));
        }

        [Fact]
        public void 日期文字只接受兩種來源格式()
        {
            Assert.Equal("20260105", "2026-01-05 13:14:15".ToDateTimeString("yyyyMMdd"));
            Assert.Equal("0105", "2026-01-05".ToDateTimeString("MMdd"));
            Assert.Null("2026/01/05".ToDateTimeString("yyyyMMdd"));
        }

        [Fact]
        public void 第一段時間區間從前一天開始()
        {
            var arguments = new object[] { "2026-01-01", "1", "1800", "0830", null, null, null, null };

            Assert.True(Private.Call<bool>(typeof(DownloadEtlNewService), "TryBuildDateRange", arguments));

            Assert.Equal(new DateTime(2025, 12, 31, 18, 0, 0), arguments[4]);
            Assert.Equal(new DateTime(2026, 1, 1, 8, 30, 0), arguments[5]);
            Assert.Equal("20260101", arguments[6]);
        }

        [Theory]
        [InlineData("2026-01-01", "180", "0830")]
        [InlineData("2026-01-01", "2500", "0830")]
        [InlineData("不是日期", "1800", "0830")]
        [InlineData("", "1800", "0830")]
        public void 時間區間不合法時回傳錯誤(string date, string start, string end)
        {
            var arguments = new object[] { date, "2", start, end, null, null, null, null };

            Assert.False(Private.Call<bool>(typeof(DownloadEtlNewService), "TryBuildDateRange", arguments));
            Assert.Equal("時間區間錯誤，請確認", arguments[7]);
        }

        [Theory]
        [InlineData("０９１２－３４５", "0912-345")]
        [InlineData("０２－１２３４　＃５６", "02-1234 #56")]
        [InlineData("0912-345", "0912-345")]
        [InlineData(null, "")]
        public void 全形電話轉為半形(string phone, string expected)
            => Assert.Equal(expected, Private.Call<string>(typeof(DownloadEtlNewService), "ToNarrowPhone", phone));

        [Fact]
        public void 簡體與繁體互相轉換()
        {
            Assert.Equal("臺灣電腦", Private.Call<string>(typeof(SeaTaxUploadService), "ConvertLanguage", "臺灣电脑", "Big5"));
            Assert.Equal("电脑", Private.Call<string>(typeof(SeaTaxUploadService), "ConvertLanguage", "電腦", "GB2312"));
        }

        [Fact]
        public void 列舉可由名稱或數字轉換()
        {
            Assert.Equal(DateType.Holiday, "holiday".ToEnum<DateType>());
            Assert.Equal(DateType.Holiday, 2.ToEnum<DateType>());
            Assert.Throws<ArgumentException>(() => "未知".ToEnum<DateType>());
            Assert.Throws<ArgumentNullException>(() => ((object)null).ToEnum<DateType>());
        }

        [Fact]
        public void 列舉代碼只接受已定義的值()
        {
            Assert.Equal(DateType.WorkDay, EnumerableExtensions.ParseNullableCode<DateType>(" workday "));
            Assert.Null(EnumerableExtensions.ParseNullableCode<DateType>("99"));
            Assert.Null(EnumerableExtensions.ParseNullableCode<DateType>(null));
        }

        [Fact]
        public void 列舉中文說明可雙向轉換()
        {
            Assert.Equal("假日", DateType.Holiday.ToDescription());
            Assert.Equal(2, "假日".ToEnumValueByDescription<DateType>());
            Assert.Null("沒有這個說明".ToEnumValueByDescription<DateType>());
            Assert.Equal(new[] { "工作天", "假日" }, EnumHelper.GetOptions<DateType>().Select(option => option.Text));
            Assert.Equal(new[] { "WorkDay", "Holiday" }, EnumHelper.GetOptions<DateType>().Select(option => option.Value));
        }

        [Fact]
        public void 包稅匯出欄位代碼可還原()
        {
            foreach (ReconciliationIncludeTaxField field in Enum.GetValues(typeof(ReconciliationIncludeTaxField)))
            {
                Assert.True(ReconciliationIncludeTaxFieldExtensions.TryParseFieldKey(field.ToFieldKey(), out var parsed));
                Assert.Equal(field, parsed);
            }

            Assert.Equal("FeeMaster.OutDateTime", ReconciliationIncludeTaxField.FeeMaster_OutDateTime.ToFieldKey());
            Assert.False(ReconciliationIncludeTaxFieldExtensions.TryParseFieldKey("999", out _));
        }

        [Fact]
        public void 分批保留順序與最後一批()
        {
            var batches = Enumerable.Range(1, 5).Batch(2).ToList();

            Assert.Equal(new[] { 2, 2, 1 }, batches.Select(batch => batch.Count));
            Assert.Equal(Enumerable.Range(1, 5), batches.SelectMany(batch => batch));
            Assert.Empty(new List<int>().Batch(2));
        }

        [Fact]
        public void 字串截斷()
        {
            Assert.Equal("新竹", "新竹物流".Truncate(2));
            Assert.Equal("新竹", "新竹".Truncate(5));
            Assert.Null(((string)null).Truncate(2));
        }

        [Fact]
        public void 一分號多件欄去除空白與重複()
        {
            var result = Private.Call<IEnumerable<string>>(typeof(AirMainComparisonService), "SplitMultiPieceHwbs", "A1, a1，B2,,  ");
            Assert.Equal(new[] { "A1", "B2" }, result);
        }

        [Fact]
        public void 測試執行環境使用台灣文化特性或結果不受影響()
        {
            // 金額解析會先用目前文化特性，逗號必須視為千分位而不是小數點。
            Assert.Equal(1234m, decimal.Parse("1,234", NumberStyles.Number, CultureInfo.CurrentCulture));
        }
    }
}
