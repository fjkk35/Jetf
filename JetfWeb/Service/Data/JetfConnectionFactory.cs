using System;
using System.Data.SqlClient;

namespace Service.Data
{
    /// <summary>
    /// 保存主機提供的連線設定。每次建立獨立的連線，交由呼叫端或 DI 容器釋放。
    /// </summary>
    public sealed class JetfConnectionFactory
    {
        private readonly string _defaultConnection;
        private readonly string _dataCenterConnection;

        public JetfConnectionFactory(string defaultConnection)
        {
            if (string.IsNullOrWhiteSpace(defaultConnection))
                throw new ArgumentException("未設定主資料庫連線。", nameof(defaultConnection));

            _defaultConnection = defaultConnection;
            // 與主連線中的跨庫 SQL 使用同一台伺服器，只切換資料庫名稱。
            _dataCenterConnection = new SqlConnectionStringBuilder(defaultConnection)
            {
                InitialCatalog = "DATA_CENTER"
            }.ConnectionString;
        }

        public SqlConnection CreateConnection() => new SqlConnection(_defaultConnection);

        public SqlConnection CreateDataCenterConnection() => new SqlConnection(_dataCenterConnection);
    }
}
