using Microsoft.EntityFrameworkCore;
using Service.Data;
using Service.Services.ShipmentInboundProcess;
using Service.Services.ShipmentInboundProcess.Domain;
using Service.Tests.Support;
using System.Linq;
using Xunit;

namespace Service.Tests.Shipments
{
    /// <summary>回倉處理的查詢條件要能轉成 SQL；只檢查轉換結果，不連線到資料庫。</summary>
    public class ShipmentInboundProcessQueryTests
    {
        [Fact]
        public void 客戶條件去除空白與重複後查詢()
        {
            var sql = Sql(new ShipmentInboundProcessRequest { CustCodes = new[] { " CN00001 ", "cn00001", "", "CN00002" } });

            Assert.Contains("[CustCode] IN (N'CN00001', N'CN00002')", sql);
        }

        [Fact]
        public void 客戶條件只有空白時不限制客戶()
        {
            Assert.DoesNotContain("WHERE", Sql(new ShipmentInboundProcessRequest { CustCodes = new[] { " ", "" } }));
        }

        private static string Sql(ShipmentInboundProcessRequest request)
        {
            using var db = TestDatabase.Jetf();
            var query = (IQueryable<ShipmentInboundEntity>)Target.Call<ShipmentInboundProcessService>("BuildWhereConditions", db.ShipmentInbounds.AsQueryable(), request);
            return query.ToQueryString();
        }
    }
}
