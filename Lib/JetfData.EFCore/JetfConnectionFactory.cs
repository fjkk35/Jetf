using Microsoft.Data.SqlClient;
using System;

namespace Service.Data
{
    /// <summary>
    /// 保存主機提供的連線設定，供 DbContext 與直接使用 ADO.NET、Dapper 的服務共用。
    /// 每次建立獨立的連線，由呼叫端或 DI 容器釋放。
    /// </summary>
    public sealed class JetfConnectionFactory
    {
        /// <summary>建立連線設定。</summary>
        /// <param name="defaultConnection">jetf 的連線字串。</param>
        /// <exception cref="ArgumentException">未設定連線字串。</exception>
        public JetfConnectionFactory(string defaultConnection)
        {
            if (string.IsNullOrWhiteSpace(defaultConnection))
            {
                throw new ArgumentException("未設定主資料庫連線。", nameof(defaultConnection));
            }

            JetfConnectionString = defaultConnection;
            // 與主連線中的跨庫 SQL 使用同一台伺服器，只切換資料庫名稱。
            DataCenterConnectionString = new SqlConnectionStringBuilder(defaultConnection)
            {
                InitialCatalog = "DATA_CENTER"
            }.ConnectionString;
        }

        internal string JetfConnectionString { get; }

        internal string DataCenterConnectionString { get; }

        /// <summary>建立尚未開啟的 jetf 連線。</summary>
        public SqlConnection CreateConnection() => new SqlConnection(JetfConnectionString);
    }
}
