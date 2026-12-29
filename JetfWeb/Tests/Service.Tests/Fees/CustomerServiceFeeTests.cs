using Service.Data;
using Service.Services.CustomerFreightPrice;
using Service.Services.CustomerFreightPrice.Domain;
using System;
using System.Linq;
using Xunit;

namespace Service.Tests.Fees
{
    /// <summary>作業服務費的輸入檢查、日期重疊與適用日期。</summary>
    public sealed class CustomerServiceFeeTests
    {
        [Theory]
        [InlineData("0")]
        [InlineData("3.25")]
        [InlineData("100")]
        public void 正確的資料通過檢查並整理客戶與日期(string rate)
        {
            var request = Request("2028-01-01", "2028-01-01");
            request.Rate = decimal.Parse(rate);
            request.CustType = " sea ";
            request.CustCode = " CN00001 ";
            request.StartDate = new DateTime(2028, 1, 1, 8, 30, 0);

            CustomerServiceFeeRules.NormalizeAndValidate(request);

            Assert.Equal(("SEA", "CN00001", new DateTime(2028, 1, 1)), (request.CustType, request.CustCode, request.StartDate.Value));
        }

        public static TheoryData<string, Action<CustomerServiceFeeSaveRequest>> InvalidRequests => new TheoryData<string, Action<CustomerServiceFeeSaveRequest>>
        {
            { "客戶類型不正確", x => x.CustType = "LAND" },
            { "未提供客戶", x => x.CustCode = " " },
            { "請輸入作業服務費 %", x => x.Rate = null },
            { "作業服務費 % 必須介於 0 到 100", x => x.Rate = -0.01m },
            { "作業服務費 % 必須介於 0 到 100", x => x.Rate = 100.01m },
            { "作業服務費 % 最多 2 位小數", x => x.Rate = 3.125m },
            { "請選擇運價開始日期", x => x.StartDate = null },
            { "請選擇運價結束日期", x => x.EndDate = null },
            { "運價結束日期不可早於運價開始日期", x => x.EndDate = x.StartDate.Value.AddDays(-1) }
        };

        [Theory]
        [MemberData(nameof(InvalidRequests))]
        public void 不正確的資料說明原因(string message, Action<CustomerServiceFeeSaveRequest> change)
        {
            var request = Request("2028-01-01", "2028-12-31");
            change(request);

            Assert.Equal(message, Assert.Throws<ArgumentException>(() => CustomerServiceFeeRules.NormalizeAndValidate(request)).Message);
        }

        [Fact]
        public void 沒有資料時說明原因()
        {
            Assert.Equal("未提供作業服務費資料", Assert.Throws<ArgumentException>(() => CustomerServiceFeeRules.NormalizeAndValidate(null)).Message);
        }

        [Theory]
        [InlineData("2028-06-30", "2028-12-31")]
        [InlineData("2027-01-01", "2028-01-01")]
        [InlineData("2028-02-01", "2028-02-02")]
        [InlineData("2027-01-01", "2029-12-31")]
        public void 日期與同客戶的紀錄重疊時不可儲存(string start, string end)
        {
            var existing = Fee(1, "2028-01-01", "2028-06-30");

            var error = Assert.Throws<ArgumentException>(() => CustomerFeeRules.EnsureNotOverlapping(Request(start, end), new[] { existing }, CustomerServiceFeeRules.Describe));

            Assert.Equal("日期與已設定的 2028-01-01 ~ 2028-06-30（3.5%）重疊，請先修改該筆的日期", error.Message);
        }

        [Fact]
        public void 日期相接或修改自己不算重疊()
        {
            var existing = new[] { Fee(1, "2028-01-01", "2028-06-30"), Fee(2, "2029-01-01", "2029-12-31") };
            CustomerFeeRules.EnsureNotOverlapping(Request("2028-07-01", "2028-12-31"), existing, CustomerServiceFeeRules.Describe);
            CustomerFeeRules.EnsureNotOverlapping(Request("2027-01-01", "2027-12-31"), Enumerable.Empty<CustomerServiceFeeEntity>(), CustomerServiceFeeRules.Describe);

            var self = Request("2028-02-01", "2028-12-31");
            self.Id = 1;
            CustomerFeeRules.EnsureNotOverlapping(self, existing, CustomerServiceFeeRules.Describe);
        }

        [Theory]
        [InlineData("2027-12-31", false)]
        [InlineData("2028-01-01", true)]
        [InlineData("2028-06-30", true)]
        [InlineData("2028-07-01", false)]
        public void 適用日期包含起迄當天(string date, bool isEffective)
        {
            var fee = Fee(1, "2028-01-01", "2028-06-30");

            Assert.Equal(isEffective, CustomerPeriodRules.IsEffective(fee, DateTime.Parse(date)));
        }

        /// <summary>可通過檢查的作業服務費資料。</summary>
        private static CustomerServiceFeeSaveRequest Request(string start, string end)
            => new CustomerServiceFeeSaveRequest { CustType = "SEA", CustCode = "CN00001", Rate = 3, StartDate = DateTime.Parse(start), EndDate = DateTime.Parse(end) };

        /// <summary>已存在的作業服務費。</summary>
        private static CustomerServiceFeeEntity Fee(int id, string start, string end)
            => new CustomerServiceFeeEntity { Id = id, CustType = "SEA", CustCode = "CN00001", Rate = 3.50m, StartDate = DateTime.Parse(start), EndDate = DateTime.Parse(end) };
    }
}
