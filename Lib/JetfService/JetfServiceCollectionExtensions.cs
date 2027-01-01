using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Service.Data;

namespace Service.Services
{
    /// <summary>
    /// 註冊各網站共用的商業邏輯服務。
    /// </summary>
    public static class JetfServiceCollectionExtensions
    {
        /// <summary>
        /// 註冊 <see cref="SjlWarehouseNoticeService"/>，與倉庫作業共用同一次要求的 DbContext，才能在同一個交易存檔。
        /// </summary>
        /// <typeparam name="TDbContext">倉庫作業使用的 DbContext，須包含 <see cref="SjlWarehouseNoticeEntity"/>。</typeparam>
        /// <param name="services">服務集合。</param>
        /// <returns>原本的服務集合。</returns>
        public static IServiceCollection AddSjlWarehouseNotice<TDbContext>(this IServiceCollection services) where TDbContext : DbContext =>
            services.AddScoped(provider => new SjlWarehouseNoticeService(provider.GetRequiredService<TDbContext>()));
    }
}
