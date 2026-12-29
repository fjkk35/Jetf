using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System;

namespace Service.Data
{
    /// <summary>
    /// 註冊 jetf 與 DATA_CENTER 的連線與 DbContext。
    /// </summary>
    public static class JetfDataServiceCollectionExtensions
    {
        // 正式資料庫的相容性層級不一定和伺服器版本相同，只使用 SQL Server 2014 就有的語法。
        private const int CompatibilityLevel = 120;

        /// <summary>
        /// 以主連線註冊 <see cref="JetfConnectionFactory"/>、<see cref="JetfDbContext"/> 與 <see cref="DataCenterDbContext"/>。
        /// 連線設定整個網站共用一份，DbContext 每次要求各建立一份。
        /// </summary>
        /// <param name="services">服務集合。</param>
        /// <param name="defaultConnection">jetf 的連線字串。DATA_CENTER 使用同一台伺服器與帳號，只切換資料庫名稱。</param>
        /// <returns>原本的服務集合。</returns>
        /// <exception cref="ArgumentException">未設定連線字串。</exception>
        public static IServiceCollection AddJetfData(this IServiceCollection services, string defaultConnection) =>
            services.AddJetfData<JetfDbContext>(defaultConnection);

        /// <summary>
        /// 與 <see cref="AddJetfData(IServiceCollection, string)"/> 相同，但要求 <see cref="JetfDbContext"/> 時改用指定的衍生類別。
        /// </summary>
        /// <typeparam name="TJetfDbContext">實際建立的 jetf DbContext。</typeparam>
        /// <param name="services">服務集合。</param>
        /// <param name="defaultConnection">jetf 的連線字串。</param>
        /// <returns>原本的服務集合。</returns>
        /// <exception cref="ArgumentException">未設定連線字串。</exception>
        public static IServiceCollection AddJetfData<TJetfDbContext>(this IServiceCollection services, string defaultConnection)
            where TJetfDbContext : JetfDbContext
        {
            var connections = new JetfConnectionFactory(defaultConnection);
            services.AddSingleton(connections);
            services.AddDbContext<JetfDbContext, TJetfDbContext>(options => options.UseJetfSqlServer(connections.JetfConnectionString));
            services.AddDbContext<DataCenterDbContext>(options => options.UseJetfSqlServer(connections.DataCenterConnectionString));
            return services;
        }

        /// <summary>
        /// 使用 SQL Server，並套用兩個資料庫共同的查詢設定。
        /// </summary>
        /// <param name="options">DbContext 設定。</param>
        /// <param name="connectionString">資料庫連線字串。</param>
        /// <returns>原本的設定。</returns>
        public static DbContextOptionsBuilder UseJetfSqlServer(this DbContextOptionsBuilder options, string connectionString) =>
            options.UseSqlServer(connectionString, sqlServer => sqlServer
                .UseCompatibilityLevel(CompatibilityLevel)
                // list.Contains(欄位) 的內容直接寫在 SQL 中（與 EF6 相同），清單超過 2,100 筆時不會超出參數數量上限。
                .UseParameterizedCollectionMode(ParameterTranslationMode.Constant));
    }
}
