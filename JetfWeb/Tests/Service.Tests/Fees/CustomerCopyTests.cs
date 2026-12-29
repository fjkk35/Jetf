using Service.Data;
using Service.EnumTax;
using Service.Services.CustomerFreightPrice;
using Service.Services.CustomerFreightPrice.Domain;
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Service.Tests.Fees
{
    /// <summary>將客戶的運價與費用複製給其他客戶：輸入檢查、內容與日期重疊。</summary>
    public sealed class CustomerCopyTests
    {
        [Fact]
        public void 去除重複的資料與客戶()
        {
            var request = new CustomerCopyRequest { PriceIds = new List<int> { 1, 1, 2 }, Targets = Targets(" CN00002 ", "cn00002", "CN00003") };
            request.Targets[0].CustType = " sea ";

            CustomerCopyRules.NormalizeAndValidate(request);

            Assert.Equal(new[] { 1, 2 }, request.PriceIds);
            Assert.Empty(request.CodFeeIds);
            Assert.Equal(new[] { ("SEA", "CN00002"), ("SEA", "CN00003") }, request.Targets.Select(x => (x.CustType, x.CustCode)));
        }

        public static TheoryData<string, CustomerCopyRequest> InvalidRequests => new TheoryData<string, CustomerCopyRequest>
        {
            { "未提供複製資料", null },
            { "請選擇要複製的資料", new CustomerCopyRequest { Targets = Targets("CN00002") } },
            { "請選擇要複製到的客戶", new CustomerCopyRequest { ContainerFeeIds = new List<int> { 1 } } },
            { "客戶類型不正確", new CustomerCopyRequest { ServiceFeeIds = new List<int> { 1 }, Targets = new List<CustomerCopyTarget> { new CustomerCopyTarget { CustType = "LAND", CustCode = "CN00002" } } } }
        };

        [Theory]
        [MemberData(nameof(InvalidRequests))]
        public void 不正確的資料說明原因(string message, CustomerCopyRequest request)
        {
            Assert.Equal(message, Assert.Throws<ArgumentException>(() => CustomerCopyRules.NormalizeAndValidate(request)).Message);
        }

        [Fact]
        public void 運價連同全部明細複製給每個客戶且不影響原資料()
        {
            var source = Price("2028-01-01", "2028-12-31");
            source.Id = 9;
            source.CreatedUser = "source";
            var result = new CustomerCopyResult();

            var copies = CustomerCopyRules.Copy(CustomerCopyRules.Price, new[] { source }, Array.Empty<CustomerFreightPriceEntity>(), Targets("CN00002", "CN00003"), result);

            Assert.Equal((2, 0), (result.CopiedCount, result.Skipped.Count));
            Assert.Equal(new[] { "CN00002", "CN00003" }, copies.Select(x => x.CustCode));
            Assert.All(copies, copy =>
            {
                Assert.Equal((0, "SEA", source.StartDate, source.EndDate, null), (copy.Id, copy.CustType, copy.StartDate, copy.EndDate, copy.CreatedUser));
                Assert.Equal((source.Supplier, source.JobType, source.BillingType, source.WeightRounding, 1), (copy.Supplier, copy.JobType, copy.BillingType, copy.WeightRounding, copy.WeightDecimals));
                var detail = Assert.Single(copy.Details);
                Assert.NotSame(source.Details.Single(), detail);
                Assert.Equal((0, 0, (FreightArea?)FreightArea.South, 0.1m, 9999m), (detail.Id, detail.CustomerFreightPriceId, detail.Area, detail.WeightFrom, detail.WeightTo));
                Assert.Equal((10m, 57m, 1m, 6m), (detail.ExtraWeightFrom, detail.BaseFee, detail.ExtraWeightUnit, detail.ExtraFee));
            });
            Assert.Equal((9, "CN00001"), (source.Id, source.CustCode));
        }

        [Fact]
        public void 各項費用的內容照原資料複製()
        {
            var result = new CustomerCopyResult();
            var service = CustomerCopyRules.Copy(CustomerCopyRules.ServiceFee, new[] { Fee("CN00001", "2028-01-01", "2028-12-31") }, Array.Empty<CustomerServiceFeeEntity>(), Targets("CN00002"), result);
            var cod = CustomerCopyRules.CodFee.Clone(new CustomerCodFeeEntity { BaseAmount = 2000, BaseFee = 30, ExtraAmount = 1000, ExtraFee = 10 });
            var container = CustomerCopyRules.ContainerFee.Clone(new CustomerContainerFeeEntity { FeePerContainer = 1500 });

            Assert.Equal(3.5m, Assert.Single(service).Rate);
            Assert.Equal((2000m, 30m, 1000m, 10m), (cod.BaseAmount, cod.BaseFee, cod.ExtraAmount, cod.ExtraFee));
            Assert.Equal(1500m, container.FeePerContainer);
        }

        [Fact]
        public void 日期重疊的不複製並說明原因其他的照常複製()
        {
            var sources = new[] { Fee("CN00001", "2028-01-01", "2028-12-31"), Fee("CN00001", "2029-01-01", "2029-12-31") };
            var existing = new[] { Fee("cn00002", "2028-12-31", "2028-12-31") };
            var targets = Targets("CN00002", "CN00003");
            targets[0].CustName = "測試客戶";
            var result = new CustomerCopyResult();

            var copies = CustomerCopyRules.Copy(CustomerCopyRules.ServiceFee, sources, existing, targets, result);

            Assert.Equal(new[] { ("CN00002", 2029), ("CN00003", 2028), ("CN00003", 2029) }, copies.Select(x => (x.CustCode, x.StartDate.Year)));
            Assert.Equal(3, result.CopiedCount);
            var skipped = Assert.Single(result.Skipped);
            Assert.Equal(
                ("CN00002", "測試客戶", "作業服務費 3.5%", "2028-01-01 ~ 2028-12-31", "2028-12-31 ~ 2028-12-31"),
                (skipped.CustCode, skipped.CustName, skipped.Content, skipped.Period, skipped.ExistingPeriod));
        }

        [Fact]
        public void 運價只有供應商與作業類型都相同才算重疊()
        {
            var clearance = Price("2028-01-01", "2028-12-31");
            clearance.JobType = FreightJobType.Clearance;
            var existing = Price("2028-01-01", "2028-12-31");
            existing.CustCode = "CN00002";
            var result = new CustomerCopyResult();

            var copies = CustomerCopyRules.Copy(CustomerCopyRules.Price, new[] { Price("2028-06-01", "2029-05-31"), clearance }, new[] { existing }, Targets("CN00002"), result);

            Assert.Equal(FreightJobType.Clearance, Assert.Single(copies).JobType);
            Assert.Equal("運價 新竹物流／派送", Assert.Single(result.Skipped).Content);
        }

        /// <summary>海運客戶。</summary>
        private static List<CustomerCopyTarget> Targets(params string[] custCodes)
            => custCodes.Select(x => new CustomerCopyTarget { CustType = "SEA", CustCode = x }).ToList();

        /// <summary>作業服務費 3.5%。</summary>
        private static CustomerServiceFeeEntity Fee(string custCode, string start, string end)
            => new CustomerServiceFeeEntity { Id = 1, CustType = "SEA", CustCode = custCode, Rate = 3.50m, StartDate = DateTime.Parse(start), EndDate = DateTime.Parse(end) };

        /// <summary>CN00001 的派送運價，有一筆明細。</summary>
        private static CustomerFreightPriceEntity Price(string start, string end) => new CustomerFreightPriceEntity
        {
            CustType = "SEA",
            CustCode = "CN00001",
            Supplier = FreightSupplier.Hct,
            JobType = FreightJobType.Delivery,
            BillingType = FreightBillingType.InboundWeight,
            WeightRounding = FreightWeightRounding.Ceiling,
            WeightDecimals = 1,
            StartDate = DateTime.Parse(start),
            EndDate = DateTime.Parse(end),
            Details = new List<CustomerFreightPriceDetailEntity>
            {
                new CustomerFreightPriceDetailEntity { Id = 5, CustomerFreightPriceId = 9, Area = FreightArea.South, WeightFrom = 0.1m, WeightTo = 9999, ExtraWeightFrom = 10, BaseFee = 57, ExtraWeightUnit = 1, ExtraFee = 6 }
            }
        };
    }
}
