using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System;

namespace Service.Data
{
    /// <summary>
    /// 註冊 jetf 與 DATA_CENTER 的 DbContext。
    /// </summary>
    public static class JetfDataServiceCollectionExtensions
    {
        /// <summary>
        /// 以主連線註冊 <see cref="JetfDbContext"/> 與 <see cref="DataCenterDbContext"/>，每次要求各建立一份。
        /// </summary>
        /// <param name="services">服務集合。</param>
        /// <param name="defaultConnection">jetf 的連線字串。DATA_CENTER 使用同一台伺服器與帳號，只切換資料庫名稱。</param>
        /// <returns>原本的服務集合。</returns>
        /// <exception cref="ArgumentException">未設定連線字串。</exception>
        public static IServiceCollection AddJetfData(this IServiceCollection services, string defaultConnection)
        {
            if (string.IsNullOrWhiteSpace(defaultConnection))
            {
                throw new ArgumentException("未設定主資料庫連線。", nameof(defaultConnection));
            }

            var dataCenterConnection = new SqlConnectionStringBuilder(defaultConnection)
            {
                InitialCatalog = "DATA_CENTER"
            }.ConnectionString;

            services.AddDbContext<JetfDbContext>(options => options.UseSqlServer(defaultConnection));
            services.AddDbContext<DataCenterDbContext>(options => options.UseSqlServer(dataCenterConnection));
            return services;
        }
    }
}
