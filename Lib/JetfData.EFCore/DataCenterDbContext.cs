using Microsoft.EntityFrameworkCore;

namespace Service.Data
{
    /// <summary>
    /// DATA_CENTER 資料庫。
    /// </summary>
    public class DataCenterDbContext : DbContext
    {
        public DataCenterDbContext(DbContextOptions<DataCenterDbContext> options) : base(options)
        {
        }

        public DbSet<AirApprovalGEntity> AirApprovalGs { get; set; }

        public DbSet<AirDetainEntity> AirDetains { get; set; }

        public DbSet<CargoStatusEntity> CargoStatuses { get; set; }

        public DbSet<CargoStatusDetailEntity> CargoStatusDetails { get; set; }

        public DbSet<CesMainOrderEntity> CesMainOrders { get; set; }

        public DbSet<SeaOrderOriginalEntity> SeaOrderOriginals { get; set; }

        public DbSet<SeaOrderEditEntity> SeaOrderEdits { get; set; }

        public DbSet<ClearanceInfoEntity> ClearanceInfos { get; set; }

        public DbSet<ClearanceTaxEntity> ClearanceTaxes { get; set; }

        public DbSet<DespatchFromEntity> DespatchFroms { get; set; }

        /// <summary>
        /// 海關核准回覆紀錄。
        /// </summary>
        public DbSet<EtlApprovalOrderEntity> EtlApprovalOrders { get; set; }

        public DbSet<EtlCniPreDeclareOrderEntity> EtlCniPreDeclareOrders { get; set; }

        public DbSet<EtlCnoPreDeclareCallbackEntity> EtlCnoPreDeclareCallbacks { get; set; }

        public DbSet<EtlFtzTaxEntity> EtlFtzTaxes { get; set; }

        public DbSet<EtlOrderInfoEntity> EtlOrderInfos { get; set; }

        public DbSet<EtlPlinkErrorEntity> EtlPlinkErrors { get; set; }

        public DbSet<EtlPlinkErrorCodeEntity> EtlPlinkErrorCodes { get; set; }

        public DbSet<EtlPreApprovalEntity> EtlPreApprovals { get; set; }

        public DbSet<EtlTactTaxEntity> EtlTactTaxes { get; set; }

        public DbSet<EtlTipcTaxEntity> EtlTipcTaxes { get; set; }

        public DbSet<MainOrderInfoEntity> MainOrderInfos { get; set; }

        public DbSet<MakeListEntity> MakeLists { get; set; }

        public DbSet<NameCertificationEntity> NameCertifications { get; set; }

        public DbSet<OrderCargoManifestEntity> OrderCargoManifests { get; set; }

        public DbSet<OrderManifestEntity> OrderManifests { get; set; }

        public DbSet<OriginalListEntity> OriginalLists { get; set; }

        public DbSet<SysAirBagEntity> SysAirBags { get; set; }

        public DbSet<SysCustEntity> SysCusts { get; set; }

        public DbSet<SysParamEntity> SysParams { get; set; }

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            // 與 EF6 的預設相同。資料表類別有標示精確度時以類別為準。
            configurationBuilder.Properties<decimal>().HavePrecision(18, 2);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // EF Core 的複合主鍵不能只用 [Key] 標示，順序與類別的 Column Order 相同。
            modelBuilder.Entity<EtlPlinkErrorCodeEntity>().HasKey(item => new { item.Remark, item.Reason });

            modelBuilder.ApplyExistingTableRules();
        }
    }
}
