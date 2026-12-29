using Service.Data;
using Service.Services.CustomerFreightPrice;
using Service.Services.CustomerFreightPrice.Domain;
using System;
using Xunit;

namespace Service.Tests.Fees
{
    /// <summary>代收手續費的輸入檢查、日期重疊與適用日期。</summary>
    public sealed class CustomerCodFeeTests
    {
        [Fact]
        public void 正確的資料通過檢查並整理客戶與日期()
        {
            var request = Request("2028-01-01", "2028-01-01");
            request.CustType = " sea ";
            request.CustCode = " CN00001 ";
            request.StartDate = new DateTime(2028, 1, 1, 8, 30, 0);

            CustomerCodFeeRules.NormalizeAndValidate(request);

            Assert.Equal(("SEA", "CN00001", new DateTime(2028, 1, 1)), (request.CustType, request.CustCode, request.StartDate.Value));
        }

        [Theory]
        [InlineData("0", "0")]
        [InlineData("1000", "0")]
        [InlineData("1000", "10.5")]
        public void 超過不另加時每加與另加可以是零(string extraAmount, string extraFee)
        {
            var request = Request("2028-01-01", "2028-12-31");
            request.BaseFee = 0;
            request.ExtraAmount = decimal.Parse(extraAmount);
            request.ExtraFee = decimal.Parse(extraFee);

            CustomerCodFeeRules.NormalizeAndValidate(request);
        }

        public static TheoryData<string, Action<CustomerCodFeeSaveRequest>> InvalidRequests => new TheoryData<string, Action<CustomerCodFeeSaveRequest>>
        {
            { "客戶類型不正確", x => x.CustType = "LAND" },
            { "未提供客戶", x => x.CustCode = " " },
            { "代收貨款金額請輸入數字", x => x.BaseAmount = null },
            { "代收貨款金額必須大於 0", x => x.BaseAmount = 0 },
            { "代收貨款金額必須介於 0 到 99,999,999", x => x.BaseAmount = 100000000 },
            { "手續費請輸入數字", x => x.BaseFee = null },
            { "手續費必須介於 0 到 99,999,999", x => x.BaseFee = -1 },
            { "每加金額請輸入數字", x => x.ExtraAmount = null },
            { "另加金額請輸入數字", x => x.ExtraFee = null },
            { "另加金額最多 2 位小數", x => x.ExtraFee = 1.234m },
            { "有另加金額時，每加金額必須大於 0", x => x.ExtraAmount = 0 },
            { "請選擇運價開始日期", x => x.StartDate = null },
            { "請選擇運價結束日期", x => x.EndDate = null },
            { "運價結束日期不可早於運價開始日期", x => x.EndDate = x.StartDate.Value.AddDays(-1) }
        };

        [Theory]
        [MemberData(nameof(InvalidRequests))]
        public void 不正確的資料說明原因(string message, Action<CustomerCodFeeSaveRequest> change)
        {
            var request = Request("2028-01-01", "2028-12-31");
            change(request);

            Assert.Equal(message, Assert.Throws<ArgumentException>(() => CustomerCodFeeRules.NormalizeAndValidate(request)).Message);
        }

        [Fact]
        public void 沒有資料時說明原因()
        {
            Assert.Equal("未提供代收手續費資料", Assert.Throws<ArgumentException>(() => CustomerCodFeeRules.NormalizeAndValidate(null)).Message);
        }

        [Theory]
        [InlineData("2028-06-30", "2028-12-31")]
        [InlineData("2027-01-01", "2028-01-01")]
        [InlineData("2028-02-01", "2028-02-02")]
        [InlineData("2027-01-01", "2029-12-31")]
        public void 日期與同客戶的紀錄重疊時不可儲存(string start, string end)
        {
            var existing = Fee(1, "2028-01-01", "2028-06-30");

            var error = Assert.Throws<ArgumentException>(() => CustomerFeeRules.EnsureNotOverlapping(Request(start, end), new[] { existing }, CustomerCodFeeRules.Describe));

            Assert.Equal("日期與已設定的 2028-01-01 ~ 2028-06-30（2,000 元內 30 元）重疊，請先修改該筆的日期", error.Message);
        }

        [Fact]
        public void 日期相接或修改自己不算重疊()
        {
            var existing = new[] { Fee(1, "2028-01-01", "2028-06-30"), Fee(2, "2029-01-01", "2029-12-31") };
            CustomerFeeRules.EnsureNotOverlapping(Request("2028-07-01", "2028-12-31"), existing, CustomerCodFeeRules.Describe);

            var self = Request("2028-02-01", "2028-12-31");
            self.Id = 1;
            CustomerFeeRules.EnsureNotOverlapping(self, existing, CustomerCodFeeRules.Describe);
        }

        [Theory]
        [InlineData("2027-12-31", false)]
        [InlineData("2028-01-01", true)]
        [InlineData("2028-06-30", true)]
        [InlineData("2028-07-01", false)]
        public void 適用日期包含起迄當天(string date, bool isEffective)
        {
            Assert.Equal(isEffective, CustomerPeriodRules.IsEffective(Fee(1, "2028-01-01", "2028-06-30"), DateTime.Parse(date)));
        }

        /// <summary>可通過檢查的代收手續費資料。</summary>
        private static CustomerCodFeeSaveRequest Request(string start, string end) => new CustomerCodFeeSaveRequest
        {
            CustType = "SEA",
            CustCode = "CN00001",
            BaseAmount = 2000,
            BaseFee = 30,
            ExtraAmount = 1000,
            ExtraFee = 10,
            StartDate = DateTime.Parse(start),
            EndDate = DateTime.Parse(end)
        };

        /// <summary>已存在的代收手續費。</summary>
        private static CustomerCodFeeEntity Fee(int id, string start, string end)
            => new CustomerCodFeeEntity { Id = id, BaseAmount = 2000.00m, BaseFee = 30.00m, StartDate = DateTime.Parse(start), EndDate = DateTime.Parse(end) };
    }
}
