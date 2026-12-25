using Newtonsoft.Json.Linq;
using Service.Data;
using Service.EnumTax;
using Service.Services.SeaShenzhenOriginal;
using Service.Tests.Support;
using System;
using System.Collections.Generic;
using Xunit;

namespace Service.Tests.Fees
{
    /// <summary>新遞深圳稅金轉檔、代收金額及新竹物流傳送內容。只驗證資料組成，不呼叫新竹物流。</summary>
    public class SeaShenzhenFeeTests
    {
        [Theory]
        [InlineData("XD", 999, null, "XD", 0, 200)]
        [InlineData("XD", 1000, null, "C", 30, 1230)]
        [InlineData("C", 500, null, "C", 30, 730)]
        [InlineData("C", 500, 0, "C", 0, 700)]
        public void 稅金達一千元改為不包稅(string payment, int tax, int? feeOverride, string includeTax, int fee, int toDlvCod)
        {
            var now = new DateTime(2026, 1, 5);
            var row = SeaShenzhenFeeTransferShared.CreateTransferRow(Original(payment), tax, "20260105", "客戶",
                SeaShenzhenTaxDataType.Jetf, null, "tester", now, feeOverride);

            Assert.Equal(includeTax, row.IncludeTax);
            Assert.Equal(fee, row.Fee);
            Assert.Equal(200, row.Cod);
            Assert.Equal(toDlvCod, row.ToDlvCod);
            Assert.Equal("S001", row.DlvInv);
            Assert.Equal(now, row.CreatedTime);
        }

        [Theory]
        [InlineData(null, 0)]
        [InlineData(2.5, 3)]
        [InlineData(3.5, 4)]
        [InlineData(-2.5, -3)]
        [InlineData(2.4, 2)]
        public void 原始代收金額四捨五入(double? value, int expected) => Assert.Equal(expected, SeaShenzhenFeeTransferShared.GetOriginalCod(value));

        [Fact]
        public void 原始託運資料只收貨款()
        {
            var row = SeaShenzhenCodTransfer.CreateOriginalRow(Original("XD"), 250);

            Assert.Equal(250, row.Cod);
            Assert.Equal(250, row.ToDlvCod);
            Assert.Equal(0, row.Fee);
            Assert.Equal("S001", row.DlvInv);
        }

        [Fact]
        public void 新竹物流傳送內容的欄位名稱與數字格式()
        {
            var log = SeaShenzhenHctClient.CreateLog(Original("C"), 1200.50);
            var item = (JObject)Assert.Single(JArray.Parse(log.RequestJson));

            Assert.Equal("P", log.Success);
            Assert.Null(log.ErrMsg);
            Assert.Equal(new[] { "epino", "ercsig", "ertel1", "eraddr", "ejamt", "eqamt", "escsno", "edelno", "eqmny" },
                new List<JProperty>(item.Properties()).ConvertAll(property => property.Name));
            Assert.Equal("1.25", (string)item["eqamt"]);
            Assert.Equal("1200.5", (string)item["eqmny"]);
            Assert.Equal("0", (string)((JObject)JArray.Parse(SeaShenzhenHctClient.CreateLog(Original("C"), null).RequestJson)[0])["eqmny"]);
        }

        [Fact]
        public void 新竹物流必要欄位不足時不可傳送()
        {
            var original = Original("C");
            original.Importer = " ";
            original.JetfSerial = null;

            var log = SeaShenzhenHctClient.CreateLog(original, 0);

            Assert.Equal("N", log.Success);
            Assert.Equal("必要欄位不足：ercsig、edelno", log.ErrMsg);
        }

        [Theory]
        [InlineData("Y", true)]
        [InlineData("r", true)]
        [InlineData("N", false)]
        [InlineData(null, false)]
        public void 新竹物流成功代碼(string code, bool expected) => Assert.Equal(expected, SeaShenzhenHctClient.IsSuccess(code));

        [Theory]
        [InlineData("1,200", false, 1200, null)]
        [InlineData("0", true, 0, null)]
        [InlineData("0", false, null, "運費需大於 0")]
        [InlineData("-1", true, null, "運費不可小於 0")]
        [InlineData("1.5", false, null, "運費需為整數")]
        [InlineData("", false, null, "運費必填")]
        public void 轉棧板費用驗證(string text, bool allowZero, int? expected, string expectedError)
        {
            var errors = new List<string>();

            Assert.Equal(expected, Private.Call<int?>(typeof(SeaShenzhenPalletDeliveryService), "ParseFee", text, "運費", errors, allowZero));
            Assert.Equal(expectedError == null ? Array.Empty<string>() : new[] { expectedError }, errors);
        }

        private static SeaShenzhenOriginalEntity Original(string payment) => new SeaShenzhenOriginalEntity
        {
            Id = 1,
            TrackingNo = "T001",
            JetfSerial = "S001",
            Importer = "測試收件人",
            ImporterPhone = "0900000000",
            ImporterAddress = "測試地址",
            TransName = "新竹物流",
            TaxPayment = payment,
            Cc = 200,
            DlvGw = 1.250m
        };
    }
}
