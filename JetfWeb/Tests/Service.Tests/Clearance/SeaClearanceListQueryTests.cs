using Microsoft.EntityFrameworkCore;
using Service.Services.SeaClearance;
using Service.Services.SeaClearance.Domain;
using Service.Tests.Support;
using System.Linq;
using Xunit;

namespace Service.Tests.Clearance
{
    /// <summary>海快後段報關系統的查詢條件要能轉成 SQL；只檢查轉換結果，不連線到資料庫。</summary>
    public class SeaClearanceListQueryTests
    {
        private const string HasStep = "[CurrentStepId] IS NOT NULL";
        private const string AbnormalStateIsEmpty = "[CurrentAbnormalStateId] IS NULL";

        [Theory]
        [InlineData(false, false)]
        [InlineData(true, false)]
        [InlineData(false, true)]
        [InlineData(true, true)]
        public void 步驟有值與異常狀態空白可分開或同時查詢(bool hasStep, bool abnormalStateIsEmpty)
        {
            var sql = Sql(new SeaClearanceRequest { HasStep = hasStep, AbnormalStateIsEmpty = abnormalStateIsEmpty });

            Assert.Equal(hasStep, sql.Contains(HasStep));
            Assert.Equal(abnormalStateIsEmpty, sql.Contains(AbnormalStateIsEmpty));
        }

        [Fact]
        public void 勾選條件與下拉選單條件一起成立()
        {
            var sql = Sql(new SeaClearanceRequest
            {
                StepId = 2,
                AbnormalStateId = 3,
                HasStep = true,
                AbnormalStateIsEmpty = true
            });

            Assert.Contains($"AND [s].{HasStep}", sql);
            Assert.Contains($"AND [s].{AbnormalStateIsEmpty}", sql);
            Assert.Contains("[CurrentAbnormalStateId] = ", sql);
        }

        private static string Sql(SeaClearanceRequest request)
        {
            using var db = TestDatabase.Jetf();
            var query = (IQueryable<SeaClearanceListQueryItem>)Target.Call<SeaClearanceService>("BuildSeaClearanceListQuery", db, request);
            return query.ToQueryString();
        }
    }
}
