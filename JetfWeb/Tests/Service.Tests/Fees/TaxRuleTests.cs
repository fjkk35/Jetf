using Service.Models.Tax;
using Service.Services.DownloadEtlNew;
using Service.Services.SeaTaxUpload;
using Service.Services.Tax;
using Service.Tests.Support;
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Service.Tests.Fees
{
    /// <summary>稅金類別的代收計算。參數順序：稅金 1、稅金 2、貨到付款、手續費，結果為派件代收、客戶代收、客戶稅金、物流代收。</summary>
    public class TaxRuleTests
    {
        private readonly TaxService _service = new TaxService();

        [Theory]
        [InlineData("P", 600, 400, 50, 30, 0, 1000, 1000, 50)]
        [InlineData("P", 600, 401, 50, 30, 1, 1000, 1000, 81)]
        [InlineData("P", 0, 0, 50, 30, 0, 0, 0, 50)]
        [InlineData("N", 600, 500, 50, 30, 1100, 0, 0, 1180)]
        [InlineData("C", 600, 500, 50, 30, 0, 1100, 1100, 50)]
        [InlineData("Y", 600, 500, 50, 30, 0, 1100, 1100, 50)]
        [InlineData("D", 600, 500, 50, 30, 1100, 0, 0, 50)]
        public void 海運稅金類別(string type, int tax1, int tax2, int cod, int fee, int transCod, int customerCod, int customerTax, int toDlvCod)
        {
            var input = new TaxCalculationInput { Tax1 = tax1, Tax2 = tax2, Cod = cod, Fee = fee };
            var calculators = new Dictionary<string, Func<TaxCalculationInput, TaxData>>
            {
                ["P"] = _service.GetTaxP,
                ["N"] = _service.GetTaxN,
                ["C"] = _service.GetTaxC,
                ["D"] = _service.GetTaxD,
                ["Y"] = _service.GetTaxY
            };

            var result = calculators[type](input);

            Assert.Equal(new[] { transCod, customerCod, customerTax, toDlvCod },
                new[] { result.TransCod, result.CustomerCod, result.CustomerTax, result.ToDlvCod });
        }

        /// <summary>空運 D 類的物流代收包含稅金與手續費，與海運 D 類不同，是目前的既有規則。</summary>
        [Theory]
        [InlineData("P", 600, 400, 50, 30, 0, 1000, 1000, 50)]
        [InlineData("P", 600, 401, 50, 30, 1, 1000, 1000, 81)]
        [InlineData("N", 600, 500, 50, 30, 1100, 0, 0, 1180)]
        [InlineData("C", 600, 500, 50, 30, 0, 1100, 1100, 50)]
        [InlineData("Y", 600, 500, 50, 30, 0, 1100, 1100, 50)]
        [InlineData("D", 600, 500, 50, 30, 1100, 0, 0, 1180)]
        public void 空運稅金類別(string type, int tax1, int tax2, int cod, int fee, int transCod, int customerCod, int customerTax, int toDlvCod)
        {
            var amounts = new TaxAmountSet { Tax1 = tax1, Tax2 = tax2, Cod = cod, Fee = fee };

            var result = Private.Call<TaxCalculationResult>(typeof(DownloadEtlNewService), $"CalculateTax{type}", amounts);

            Assert.Equal(new[] { transCod, customerCod, customerTax, toDlvCod },
                new[] { result.TransCod, result.CustomerCod, result.CustomerTax, result.ToDlvCod });
        }

        [Fact]
        public void 沒有輸入時全部為零()
        {
            var result = _service.GetTaxP(null);
            Assert.Equal(0, result.TransCod + result.CustomerCod + result.CustomerTax + result.ToDlvCod);
        }

        [Theory]
        [InlineData("新竹物流", "+886-912-345-678", true)]
        [InlineData("黑貓", "0912345678", false)]
        [InlineData("新竹物流", "0900000000", false)]
        [InlineData("新竹物流", "", false)]
        public void 海運特殊客戶以電話末九碼比對(string company, string phone, bool expected)
            => Assert.Equal(expected, _service.IsSeaSpecial(new[] { null, "0912345678" }, company, phone));

        [Theory]
        [InlineData("新竹物流", true)]
        [InlineData("新瑞宅配", true)]
        [InlineData("捷豐", true)]
        [InlineData("黑貓", false)]
        public void 空運特殊客戶限定派件公司(string company, bool expected)
            => Assert.Equal(expected, Private.Call<bool>(typeof(DownloadEtlNewService), "IsSpecialEtlCustomer",
                company, "0912-345-678", new HashSet<string> { "912345678" }));

        [Fact]
        public void 菜鳥P明細共用一千元額度且手續費與貨款只收一次()
        {
            var rows = SeaTaxUploadService.CreateCainiaoPDetailRows(new[]
            {
                new FeeMasterDetailSourceRow { Tax = "700", Cod = "50", Fee = "30" },
                new FeeMasterDetailSourceRow { Tax = "500", Cod = "50", Fee = "30" },
                new FeeMasterDetailSourceRow { Tax = "100", Cod = "50", Fee = "30" }
            });

            Assert.Equal(new[] { "700", "300", "0" }, rows.Select(row => row.CustomerTax));
            Assert.Equal(new[] { "0", "200", "100" }, rows.Select(row => row.TransCod));
            Assert.Equal(new[] { "50", "0", "0" }, rows.Select(row => row.Cod));
            Assert.Equal(new[] { "0", "30", "0" }, rows.Select(row => row.Fee));
            Assert.Equal(new[] { "50", "230", "100" }, rows.Select(row => row.ToDlvCod));
            Assert.Empty(SeaTaxUploadService.CreateCainiaoPDetailRows(null));
        }
    }
}
