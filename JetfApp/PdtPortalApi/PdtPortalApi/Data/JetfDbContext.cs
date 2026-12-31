using Microsoft.EntityFrameworkCore;
using PdtPortalApi.Models.Entities;
using SjlWarehouseNoticeEntity = Service.Data.SjlWarehouseNoticeEntity;

namespace PdtPortalApi.Data;

public sealed class JetfDbContext(DbContextOptions<JetfDbContext> options) : DbContext(options)
{
	public DbSet<UserMasterEntity> UserMasters => Set<UserMasterEntity>();

	public DbSet<ShipmentInboundSourceTypeEntity> ShipmentInboundSourceTypes => Set<ShipmentInboundSourceTypeEntity>();

	public DbSet<ShipmentInboundEntity> ShipmentInbounds => Set<ShipmentInboundEntity>();

    /// <summary>要通知捷利的倉庫作業，資料表類別與 JetfWeb 共用。</summary>
    public DbSet<SjlWarehouseNoticeEntity> SjlWarehouseNotices => Set<SjlWarehouseNoticeEntity>();

    public DbSet<ShipmentInboundExceptionEntity> ShipmentInboundExceptions => Set<ShipmentInboundExceptionEntity>();

    public DbSet<ShipmentInboundExceptionReasonEntity> ShipmentInboundExceptionReasons => Set<ShipmentInboundExceptionReasonEntity>();

    public DbSet<ShipmentInboundEditHistoryEntity> ShipmentInboundEditHistories => Set<ShipmentInboundEditHistoryEntity>();

	public DbSet<FeeMasterEntity> FeeMasters => Set<FeeMasterEntity>();

    public DbSet<SeaShenzhenTrackingNoRangeEntity> SeaShenzhenTrackingNoRanges => Set<SeaShenzhenTrackingNoRangeEntity>();

    public DbSet<SeaShenzhenOriginalEntity> SeaShenzhenOriginals => Set<SeaShenzhenOriginalEntity>();

    public DbSet<FeeMasterCodEntity> FeeMasterCods => Set<FeeMasterCodEntity>();

    public DbSet<B6fUnpackingUploadEntity> B6fUnpackingUploads => Set<B6fUnpackingUploadEntity>();

    public DbSet<PdtUnpackingEntity> PdtUnpackings => Set<PdtUnpackingEntity>();

    public DbSet<TelegramBotConfigEntity> TelegramBotConfigs => Set<TelegramBotConfigEntity>();
}
