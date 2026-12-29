using Microsoft.EntityFrameworkCore;
using Service.Data;

namespace Service.Tests.Support
{
    /// <summary>
    /// 提供服務建構式需要的 DbContext，使用和網站相同的查詢設定。測試不會查詢資料，因此不會連線到任何資料庫。
    /// </summary>
    internal static class TestDatabase
    {
        private const string Connection = "Server=unit-test.invalid;Database=jetf;Integrated Security=true;Connect Timeout=1";

        public static JetfDbContext Jetf() => new JetfDbContext(Options<JetfDbContext>());

        public static DataCenterDbContext DataCenter() => new DataCenterDbContext(Options<DataCenterDbContext>());

        private static DbContextOptions<TContext> Options<TContext>() where TContext : DbContext
        {
            var builder = new DbContextOptionsBuilder<TContext>();
            builder.UseJetfSqlServer(Connection);
            return builder.Options;
        }
    }
}
