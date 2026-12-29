using Service.Data;
using Service.Services.CustomerFreightPrice;
using Service.Services.CustomerFreightPrice.Domain;
using System;
using Xunit;

namespace Service.Tests.Fees
{
    /// <summary>櫃務費的輸入檢查與日期重疊。</summary>
    public sealed class CustomerContainerFeeTests
    {
        [Theory]
        [InlineData("0")]
        [InlineData("1500")]
        [InlineData("99999999")]
        [InlineData("1500.25")]
        public void 正確的資料通過檢查並整理客戶與日期(string fee)
        {
            var request = Request("2028-01-01", "2028-01-01");
            request.FeePerContainer = decimal.Parse(fee);
            request.CustType = " sea ";
            request.CustCode = " CN00001 ";
            request.StartDate = new DateTime(2028, 1, 1, 8, 30, 0);

            CustomerContainerFeeRules.NormalizeAndValidate(request);

            Assert.Equal(("SEA", "CN00001", new DateTime(2028, 1, 1)), (request.CustType, request.CustCode, request.StartDate.Value));
        }

        public static TheoryData<string, Action<CustomerContainerFeeSaveRequest>> InvalidRequests => new TheoryData<string, Action<CustomerContainerFeeSaveRequest>>
        {
            { "客戶類型不正確", x => x.CustType = "LAND" },
            { "未提供客戶", x => x.CustCode = " " },
            { "每櫃金額請輸入數字", x => x.FeePerContainer = null },
            { "每櫃金額必須介於 0 到 99,999,999", x => x.FeePerContainer = -1 },
            { "每櫃金額必須介於 0 到 99,999,999", x => x.FeePerContainer = 100000000 },
            { "每櫃金額最多 2 位小數", x => x.FeePerContainer = 1.234m },
            { "請選擇運價開始日期", x => x.StartDate = null },
            { "請選擇運價結束日期", x => x.EndDate = null },
            { "運價結束日期不可早於運價開始日期", x => x.EndDate = x.StartDate.Value.AddDays(-1) }
        };

        [Theory]
        [MemberData(nameof(InvalidRequests))]
        public void 不正確的資料說明原因(string message, Action<CustomerContainerFeeSaveRequest> change)
        {
            var request = Request("2028-01-01", "2028-12-31");
            change(request);

            Assert.Equal(message, Assert.Throws<ArgumentException>(() => CustomerContainerFeeRules.NormalizeAndValidate(request)).Message);
        }

        [Fact]
        public void 沒有資料時說明原因()
        {
            Assert.Equal("未提供櫃務費資料", Assert.Throws<ArgumentException>(() => CustomerContainerFeeRules.NormalizeAndValidate(null)).Message);
        }

        [Fact]
        public void 日期與同客戶的紀錄重疊時不可儲存()
        {
            var existing = new CustomerContainerFeeEntity { Id = 1, FeePerContainer = 1500.00m, StartDate = new DateTime(2028, 1, 1), EndDate = new DateTime(2028, 6, 30) };

            var error = Assert.Throws<ArgumentException>(() => CustomerFeeRules.EnsureNotOverlapping(Request("2028-06-30", "2028-12-31"), new[] { existing }, CustomerContainerFeeRules.Describe));

            Assert.Equal("日期與已設定的 2028-01-01 ~ 2028-06-30（每櫃 1,500 元）重疊，請先修改該筆的日期", error.Message);
        }

        /// <summary>可通過檢查的櫃務費資料。</summary>
        private static CustomerContainerFeeSaveRequest Request(string start, string end)
            => new CustomerContainerFeeSaveRequest { CustType = "SEA", CustCode = "CN00001", FeePerContainer = 1500, StartDate = DateTime.Parse(start), EndDate = DateTime.Parse(end) };
    }
}
