using Microsoft.EntityFrameworkCore;

namespace Service.Data
{
    /// <summary>
    /// TaxPortalApi 使用的 jetf 資料庫，更新貨件時會檢查是否已被其他人出庫。
    /// JetfWeb 需要修改已出庫的貨件，不使用這項檢查。
    /// </summary>
    public sealed class TaxPortalJetfDbContext : JetfDbContext
    {
        public TaxPortalJetfDbContext(DbContextOptions<TaxPortalJetfDbContext> options) : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // 儲存時檢查出庫日期是否和讀取時相同，避免更新到剛出庫的貨件。
            modelBuilder.Entity<ShipmentInboundEntity>().Property(item => item.OutboundDate).IsConcurrencyToken();
        }
    }
}
