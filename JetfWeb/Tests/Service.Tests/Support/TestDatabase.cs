using Service.Data;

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
    }
}
