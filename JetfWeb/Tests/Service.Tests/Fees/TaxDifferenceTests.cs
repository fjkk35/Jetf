using Service.Models.CustomerTaxCalculate;
using Service.Services.CustomerTaxCalculate;
using Service.Tests.Support;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Service.Tests.Fees
{
    /// <summary>客戶稅金計算：稅金總表與清關稅金的差異。</summary>
    public class TaxDifferenceTests
    {
        [Fact]
        public void 只列出金額不同的提單並依差異絕對值由大到小排序()
        {
            var clearance = new List<CustomerTaxCalculateDataModel>
            {
                new CustomerTaxCalculateDataModel { BL_NO = "相同", TAX_AMOUNT = 60 },
                new CustomerTaxCalculateDataModel { BL_NO = "相同", TAX_AMOUNT = 40 },
                new CustomerTaxCalculateDataModel { BL_NO = "少收", TAX_AMOUNT = 500 },
                new CustomerTaxCalculateDataModel { BL_NO = "只在清關", TAX_AMOUNT = 999 }
            };
            var master = new List<CustomerTaxFeeMasterDataModel>
            {
                Master("相同", 100, null), Master("只在總表", 10, 20), Master("少收", 100, 50), Master(null, 1, 1)
            };

            var result = (List<TaxDifferenceItemModel>)Target.Call<CustomerTaxCalculateService>("CalculateTaxDifference", clearance, master);

            Assert.Equal(new[] { ("少收", -350m), ("只在總表", 30m) }, result.Select(item => (item.FeeMasterData.TRACKINGNO, item.DifferenceAmount)));
        }

        [Fact]
        public void 同一提單的每筆總表都帶出相同差異()
        {
            var clearance = new List<CustomerTaxCalculateDataModel> { new CustomerTaxCalculateDataModel { BL_NO = "A", TAX_AMOUNT = 100 } };
            var master = new List<CustomerTaxFeeMasterDataModel> { Master("A", 100, 0), Master("A", 20, 5), Master("B", 0, 0) };

            var result = (List<CustomerTaxFeeMasterDataModel>)Target.Call<CustomerTaxCalculateService>("CalculateDifferenceAmounts", master, clearance);

            Assert.Equal(new[] { 25, 25, 0 }, result.Select(item => item.DIFF_AMOUNT));
        }

        private static CustomerTaxFeeMasterDataModel Master(string trackingNo, int? tax1, int? tax2) =>
            new CustomerTaxFeeMasterDataModel { TRACKINGNO = trackingNo, TAX1 = tax1, TAX2 = tax2 };
    }
}
