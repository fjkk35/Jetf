using Service.Data;
using Service.EnumTax;
using Service.Services.CustomerFreightPrice;
using System.Collections.Generic;
using Xunit;

namespace Service.Tests.Fees
{
    /// <summary>依客戶運價的重量段、續重與進位方式計算運費。</summary>
    public sealed class CustomerFreightCalculatorTests
    {
        [Theory]
        [InlineData("1", 90)]
        [InlineData("50", 90)]
        [InlineData("50.01", 140)]
        [InlineData("60", 140)]
        [InlineData("190", 140)]
        [InlineData("190.5", 165)]
        [InlineData("200", 165)]
        [InlineData("201", 190)]
        [InlineData("1000", 2165)]
        public void 依重量段計算並加收續重(string weight, int expected) =>
            Assert.Equal(expected, CustomerFreightCalculator.Calculate(Price(), null, decimal.Parse(weight)));

        [Theory]
        [InlineData("0")]
        [InlineData("-1")]
        [InlineData("1001")]
        public void 不在任何重量段內時沒有運費(string weight) =>
            Assert.Null(CustomerFreightCalculator.Calculate(Price(), null, decimal.Parse(weight)));

        [Fact]
        public void 只使用指定地區的明細()
        {
            var price = Price();

            Assert.Equal(300, CustomerFreightCalculator.Calculate(price, FreightArea.North, 10));
            Assert.Equal(90, CustomerFreightCalculator.Calculate(price, null, 10));
            Assert.Null(CustomerFreightCalculator.Calculate(price, FreightArea.South, 10));
        }

        [Theory]
        [InlineData(FreightWeightRounding.Ceiling, 0, "50.1", 140)]
        [InlineData(FreightWeightRounding.Round, 0, "50.4", 90)]
        [InlineData(FreightWeightRounding.Round, 0, "50.5", 140)]
        [InlineData(FreightWeightRounding.Floor, 0, "50.9", 90)]
        [InlineData(FreightWeightRounding.Ceiling, 1, "190.01", 165)]
        public void 依進位方式與小數位數決定計費重量(FreightWeightRounding rounding, int decimals, string weight, int expected)
        {
            var price = Price();
            price.WeightRounding = rounding;
            price.WeightDecimals = decimals;

            Assert.Equal(expected, CustomerFreightCalculator.Calculate(price, null, decimal.Parse(weight)));
        }

        /// <summary>不分地區：50KG 內 90 元、190KG 內 140 元，超過後每 10KG 加 25 元；北部一律 300 元。</summary>
        private static CustomerFreightPriceEntity Price() => new CustomerFreightPriceEntity
        {
            WeightRounding = FreightWeightRounding.Ceiling,
            WeightDecimals = 0,
            Details = new List<CustomerFreightPriceDetailEntity>
            {
                new CustomerFreightPriceDetailEntity { Area = FreightArea.North, WeightFrom = 1, WeightTo = 1000, BaseFee = 300 },
                new CustomerFreightPriceDetailEntity { WeightFrom = 1, WeightTo = 50, BaseFee = 90 },
                new CustomerFreightPriceDetailEntity { WeightFrom = 51, WeightTo = 190, BaseFee = 140 },
                new CustomerFreightPriceDetailEntity
                {
                    WeightFrom = 190.1m,
                    WeightTo = 1000,
                    ExtraWeightFrom = 190,
                    BaseFee = 140,
                    ExtraWeightUnit = 10,
                    ExtraFee = 25
                }
            }
        };
    }
}
