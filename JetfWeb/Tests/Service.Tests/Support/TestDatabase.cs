using Service.Data;
using System.Data.Common;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Runtime.CompilerServices;

namespace Service.Tests.Support
{
    /// <summary>
    /// 提供服務建構式需要的 DbContext。測試不會查詢資料，因此不會連線到任何資料庫。
    /// </summary>
    internal static class TestDatabase
    {
        private static readonly JetfConnectionFactory Connections =
            new JetfConnectionFactory("Server=unit-test.invalid;Database=jetf;Integrated Security=true;Connect Timeout=1");

        public static JetfDbContext Jetf() => new JetfDbContext(Connections);

        public static DataCenterDbContext DataCenter() => new DataCenterDbContext(Connections);

        /// <summary>固定 SQL Server 版本，讓 Entity Framework 不用連線詢問版本，就能把查詢轉成 SQL。</summary>
        [ModuleInitializer]
        internal static void UseFixedServerVersion()
        {
            DbConfiguration.Loaded += (_, e) => e.ReplaceService<IManifestTokenResolver>((_, _) => new FixedServerVersion());
        }

        private sealed class FixedServerVersion : IManifestTokenResolver
        {
            public string ResolveManifestToken(DbConnection connection) => "2012";
        }
    }
}
