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
    /// <summary>客戶運價建檔的輸入檢查、日期重疊與重量段推算。</summary>
    public sealed class CustomerFreightPriceTests
    {
        [Fact]
        public void 重量段起接在同地區前一段後面並依地區與重量排序()
        {
            var details = new List<CustomerFreightPriceDetailRequest>
            {
                Detail(FreightArea.Central, 1), Detail(FreightArea.North, 9999), Detail(FreightArea.North, 1), Detail(FreightArea.North, 10), Detail(null, 5)
            };

            var result = CustomerFreightPriceRules.BuildDetails(details, 0);

            Assert.Equal(new[]
            {
                ((FreightArea?)null, 1m, 5m),
                (FreightArea.North, 1m, 1m), (FreightArea.North, 2m, 10m), (FreightArea.North, 11m, 9999m),
                (FreightArea.Central, 1m, 1m)
            }, result.Select(x => (x.Area, x.WeightFrom, x.WeightTo)));
        }

        [Theory]
        [InlineData(0, "1", "2")]
        [InlineData(1, "0.1", "1.1")]
        [InlineData(2, "0.01", "1.01")]
        public void 重量段起依重量小數位數遞增(int decimals, string first, string second)
        {
            var result = CustomerFreightPriceRules.BuildDetails(new[] { Detail(null, 1), Detail(null, 10) }, decimals);

            Assert.Equal(new[] { decimal.Parse(first), decimal.Parse(second) }, result.Select(x => x.WeightFrom));
        }

        [Fact]
        public void 明細金額原樣帶入()
        {
            var detail = new CustomerFreightPriceDetailRequest { Area = FreightArea.OuterIslands, WeightTo = 9999, ExtraWeightFrom = 10, BaseFee = 65.5m, ExtraWeightUnit = 1, ExtraFee = 6 };

            var result = Assert.Single(CustomerFreightPriceRules.BuildDetails(new[] { detail }, 0));

            Assert.Equal((10m, 65.5m, 1m, 6m), (result.ExtraWeightFrom, result.BaseFee, result.ExtraWeightUnit, result.ExtraFee));
        }

        [Fact]
        public void 正確的資料通過檢查並整理客戶與日期()
        {
            var request = Request();
            request.CustType = " sea ";
            request.CustCode = " CN00001 ";
            request.StartDate = new DateTime(2028, 1, 1, 8, 30, 0);
            request.EndDate = new DateTime(2028, 1, 1);

            CustomerFreightPriceRules.NormalizeAndValidate(request);

            Assert.Equal(("SEA", "CN00001", new DateTime(2028, 1, 1)), (request.CustType, request.CustCode, request.StartDate.Value));
        }

        public static TheoryData<string, Action<CustomerFreightPriceSaveRequest>> InvalidRequests => new TheoryData<string, Action<CustomerFreightPriceSaveRequest>>
        {
            { "請選擇客戶類型", x => x.CustType = "" },
            { "請選擇客戶類型", x => x.CustType = "LAND" },
            { "請選擇客戶類型", x => x.CustType = "0" },
            { "請選擇客戶", x => x.CustCode = " " },
            { "請選擇供應商名稱", x => x.Supplier = null },
            { "請選擇作業類型", x => x.JobType = (FreightJobType)99 },
            { "請選擇計費類型", x => x.BillingType = null },
            { "請選擇重量進位方式", x => x.WeightRounding = null },
            { "請選擇重量小數位數", x => x.WeightDecimals = null },
            { "請選擇重量小數位數", x => x.WeightDecimals = 3 },
            { "請選擇運價開始日期", x => x.StartDate = null },
            { "請選擇運價結束日期", x => x.EndDate = null },
            { "運價結束日期不可早於運價開始日期", x => x.EndDate = x.StartDate.Value.AddDays(-1) },
            { "請至少新增一筆運價明細", x => x.Details = null },
            { "請至少新增一筆運價明細", x => x.Details.Clear() },
            { "第 1 筆明細：地區不正確", x => x.Details[0].Area = (FreightArea)99 },
            { "第 1 筆明細：重量段止請輸入數字", x => x.Details[0].WeightTo = null },
            { "第 1 筆明細：重量段止必須大於 0", x => x.Details[0].WeightTo = 0 },
            { "第 1 筆明細：重量段止必須是整數", x => x.Details[0].WeightTo = 1.5m },
            { "第 1 筆明細：續重起必須介於 0 到 99,999,999", x => x.Details[0].ExtraWeightFrom = -1 },
            { "第 1 筆明細：基本運費請輸入數字", x => x.Details[0].BaseFee = null },
            { "第 1 筆明細：基本運費必須介於 0 到 99,999,999", x => x.Details[0].BaseFee = 100000000 },
            { "第 1 筆明細：基本運費最多 2 位小數", x => x.Details[0].BaseFee = 1.234m },
            { "第 1 筆明細：有加價時，續重KG 必須大於 0", x => x.Details[0].ExtraFee = 5 },
            { "地區「北」的重量段止 10 重複", x => x.Details.AddRange(new[] { Detail(FreightArea.North, 10), Detail(FreightArea.North, 10.0m) }) },
            { "地區「不分地區」的重量段止 10 重複", x => x.Details.AddRange(new[] { Detail(null, 10), Detail(null, 10) }) }
        };

        [Theory]
        [MemberData(nameof(InvalidRequests))]
        public void 不正確的資料說明原因(string message, Action<CustomerFreightPriceSaveRequest> change)
        {
            var request = Request();
            change(request);

            Assert.Equal(message, Assert.Throws<ArgumentException>(() => CustomerFreightPriceRules.NormalizeAndValidate(request)).Message);
        }

        [Fact]
        public void 不同地區可以有相同的重量段止()
        {
            var request = Request();
            request.Details.Add(Detail(FreightArea.South, 1));
            request.Details.Add(Detail(null, 1));

            CustomerFreightPriceRules.NormalizeAndValidate(request);
        }

        [Theory]
        [InlineData("2028-01-01", "2028-06-30")]
        [InlineData("2028-06-30", "2028-12-31")]
        [InlineData("2027-01-01", "2028-01-01")]
        [InlineData("2028-02-01", "2028-02-02")]
        [InlineData("2027-01-01", "2029-12-31")]
        public void 運價日期重疊時不可儲存(string start, string end)
        {
            var error = Assert.Throws<ArgumentException>(() => CustomerFreightPriceRules.EnsureNotOverlapping(Request(start, end), new[] { Price(7, "2028-01-01", "2028-06-30") }));

            Assert.Equal("相同客戶、供應商、作業類型的運價日期重疊，運價編號 7：2028-01-01 ~ 2028-06-30", error.Message);
        }

        [Fact]
        public void 運價日期相接或修改自己不算重疊()
        {
            var existing = new[] { Price(1, "2028-01-01", "2028-06-30"), Price(2, "2029-01-01", "2029-12-31") };
            CustomerFreightPriceRules.EnsureNotOverlapping(Request("2028-07-01", "2028-12-31"), existing);
            CustomerFreightPriceRules.EnsureNotOverlapping(Request("2028-01-01", "2028-12-31"), Enumerable.Empty<CustomerFreightPriceEntity>());

            var self = Request("2028-02-01", "2028-12-31");
            self.Id = 1;
            CustomerFreightPriceRules.EnsureNotOverlapping(self, existing);
        }

        /// <summary>指定起迄日期、其餘內容正確的運價資料。</summary>
        private static CustomerFreightPriceSaveRequest Request(string start, string end)
        {
            var request = Request();
            request.StartDate = DateTime.Parse(start);
            request.EndDate = DateTime.Parse(end);
            return request;
        }

        /// <summary>已存在的運價，只有檢查日期重疊需要的欄位。</summary>
        private static CustomerFreightPriceEntity Price(int id, string start, string end)
            => new CustomerFreightPriceEntity { Id = id, StartDate = DateTime.Parse(start), EndDate = DateTime.Parse(end) };

        /// <summary>可通過檢查的運價資料，各測試再改成要檢查的內容。</summary>
        private static CustomerFreightPriceSaveRequest Request() => new CustomerFreightPriceSaveRequest
        {
            CustType = "SEA",
            CustCode = "CN00001",
            Supplier = FreightSupplier.Hct,
            JobType = FreightJobType.Delivery,
            BillingType = FreightBillingType.InboundWeight,
            WeightRounding = FreightWeightRounding.Ceiling,
            WeightDecimals = 0,
            StartDate = new DateTime(2028, 1, 1),
            EndDate = new DateTime(2028, 12, 31),
            Details = new List<CustomerFreightPriceDetailRequest> { Detail(FreightArea.North, 1) }
        };

        /// <summary>可通過檢查的一筆明細。</summary>
        private static CustomerFreightPriceDetailRequest Detail(FreightArea? area, decimal weightTo)
            => new CustomerFreightPriceDetailRequest { Area = area, WeightTo = weightTo, ExtraWeightFrom = 0, BaseFee = 57, ExtraWeightUnit = 0, ExtraFee = 0 };
    }
}
