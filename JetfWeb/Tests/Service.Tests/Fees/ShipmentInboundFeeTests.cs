using Service.EnumTax;
using Service.Services.ShipmentInboundCommon;
using System;
using Xunit;

namespace Service.Tests.Fees
{
    /// <summary>貨件入庫的倉租與手續費規則。</summary>
    public class ShipmentInboundFeeTests
    {
        [Theory]
        [InlineData(0, 0)]
        [InlineData(15, 0)]
        [InlineData(16, 1)]
        [InlineData(40, 25)]
        [InlineData(-3, 0)]
        public void 倉租從第十六天開始(int elapsedDays, int expected)
        {
            var inbound = new DateTime(2026, 1, 1, 23, 59, 0);
            Assert.Equal(expected, ShipmentInboundFeePolicy.CalculateStorageDays(inbound, inbound.Date.AddDays(elapsedDays)));
        }

        [Theory]
        [InlineData("大", 20)]
        [InlineData(" 中 ", 10)]
        [InlineData("小", 5)]
        [InlineData("特大", null)]
        [InlineData(null, null)]
        public void 每日倉租依尺寸(string size, int? expected) =>
            Assert.Equal((expected, expected.HasValue), (ShipmentInboundFeePolicy.GetDailyStorageFee(size), ShipmentInboundFeePolicy.IsValidSize(size)));

        [Theory]
        [InlineData(15, "大", 0)]
        [InlineData(15, null, 0)]
        [InlineData(16, "大", 20)]
        [InlineData(25, " 中 ", 100)]
        [InlineData(40, "小", 125)]
        [InlineData(16, null, null)]
        [InlineData(16, "特大", null)]
        public void 累計倉租費(int elapsedDays, string size, int? expected)
        {
            var inbound = new DateTime(2026, 1, 1, 23, 59, 0);
            Assert.Equal(expected, ShipmentInboundFeePolicy.CalculateStorageFee(inbound, size, inbound.Date.AddDays(elapsedDays).AddHours(8)));
        }

        [Theory]
        [InlineData("00001", 100, null, null, 30)]
        [InlineData("00001", null, 1, null, 30)]
        [InlineData("00001", null, null, 1, 30)]
        [InlineData("00001", 0, null, null, 0)]
        [InlineData(" 00043 ", 100, 100, 100, 0)]
        [InlineData("00041", 100, null, null, 0)]
        public void 入庫手續費(string customer, int? tax, int? clearanceFee, int? freight, int expected)
            => Assert.Equal(expected, ShipmentInboundFeePolicy.CalculateInboundFee(customer, tax, clearanceFee, freight));

        [Theory]
        [InlineData("00001", ShipmentInboundProcessType.SelfPickup, ShipmentInboundProcessTransNo.Hct, ShipmentInboundFreightPayerNo.Consignee, 100, 100, 0)]
        [InlineData("00043", ShipmentInboundProcessType.NewTrackingNo, ShipmentInboundProcessTransNo.Hct, ShipmentInboundFreightPayerNo.Customer, 100, 0, 30)]
        [InlineData("00043", ShipmentInboundProcessType.NewTrackingNo, ShipmentInboundProcessTransNo.Hct, ShipmentInboundFreightPayerNo.Customer, 0, 100, 0)]
        [InlineData("00001", ShipmentInboundProcessType.NewTrackingNo, ShipmentInboundProcessTransNo.SevenEleven, ShipmentInboundFreightPayerNo.Consignee, 0, 0, 30)]
        [InlineData("00001", ShipmentInboundProcessType.NewTrackingNo, ShipmentInboundProcessTransNo.SevenEleven, ShipmentInboundFreightPayerNo.Customer, 100, 100, 0)]
        [InlineData("00001", ShipmentInboundProcessType.TransferFromOriginal, ShipmentInboundProcessTransNo.SevenEleven, ShipmentInboundFreightPayerNo.Customer, 0, 100, 30)]
        [InlineData("00001", ShipmentInboundProcessType.NewTrackingNo, ShipmentInboundProcessTransNo.Hct, ShipmentInboundFreightPayerNo.Consignee, 0, 0, 0)]
        public void 回倉處理手續費(string customer, ShipmentInboundProcessType type, ShipmentInboundProcessTransNo company,
            ShipmentInboundFreightPayerNo payer, int freight, int tax, int expected)
            => Assert.Equal(expected, ShipmentInboundFeePolicy.CalculateProcessFee(customer, type, (byte)company, (byte)payer, freight, tax, 0));

        [Fact]
        public void 特殊客戶手續費歸零而一般客戶保留空值()
        {
            Assert.Equal(0, ShipmentInboundFeePolicy.NormalizeFee("00043", (int?)null));
            Assert.Null(ShipmentInboundFeePolicy.NormalizeFee("00001", (int?)null));
            Assert.Equal(30, ShipmentInboundFeePolicy.NormalizeFee("00001", 30));
        }
    }
}
