using Microsoft.EntityFrameworkCore;

namespace Service.Data
{
    /// <summary>
    /// jetf 資料庫。
    /// </summary>
    public class JetfDbContext : DbContext
    {
        public JetfDbContext(DbContextOptions<JetfDbContext> options) : base(options)
        {
        }

        /// <summary>供衍生類別使用自己的設定建立。</summary>
        protected JetfDbContext(DbContextOptions options) : base(options)
        {
        }

        public DbSet<ShipmentInboundEntity> ShipmentInbounds { get; set; }

        public DbSet<ShipmentInboundProcessStageEntity> ShipmentInboundProcessStages { get; set; }

        public DbSet<SeaClearanceEntity> SeaClearances { get; set; }

        public DbSet<SeaClearanceDetailEntity> SeaClearanceDetails { get; set; }

        public DbSet<SeaClearanceAbnormalStateEntity> SeaClearanceAbnormalStates { get; set; }

        public DbSet<SeaClearanceAbnormalStateDetailEntity> SeaClearanceAbnormalStateDetails { get; set; }

        public DbSet<SeaClearanceAuthorizationFormEntity> SeaClearanceAuthorizationForms { get; set; }

        public DbSet<SeaClearanceAuthorizationFormDetailEntity> SeaClearanceAuthorizationFormDetails { get; set; }

        public DbSet<SeaClearanceDetailApprovalCategoryEntity> SeaClearanceDetailApprovalCategories { get; set; }

        public DbSet<SeaClearanceDetailEditHistoryEntity> SeaClearanceDetailEditHistories { get; set; }

        public DbSet<SeaClearanceDetailGb301Entity> SeaClearanceDetailGb301s { get; set; }

        public DbSet<SeaClearanceDetailGb321Entity> SeaClearanceDetailGb321s { get; set; }

        public DbSet<SeaClearanceDetailOriginalMappingEntity> SeaClearanceDetailOriginalMappings { get; set; }

        public DbSet<SeaClearanceFeeEntity> SeaClearanceFees { get; set; }

        public DbSet<SeaClearanceGb301Entity> SeaClearanceGb301s { get; set; }

        public DbSet<SeaClearanceProcessorEntity> SeaClearanceProcessors { get; set; }

        public DbSet<SeaClearanceRemarkEntity> SeaClearanceRemarks { get; set; }

        public DbSet<SeaClearanceStepEntity> SeaClearanceSteps { get; set; }

        public DbSet<SeaClearanceStepDetailEntity> SeaClearanceStepDetails { get; set; }

        public DbSet<CustomsBrokerEntity> CustomsBrokers { get; set; }

        public DbSet<CustomsBrokerageEntity> CustomsBrokerages { get; set; }

        public DbSet<AbnormalStateEntity> AbnormalStates { get; set; }

        public DbSet<AbnormalStateDetailEntity> AbnormalStateDetails { get; set; }

        public DbSet<ApprovalCategoryEntity> ApprovalCategories { get; set; }

        public DbSet<AuthorizationFormEntity> AuthorizationForms { get; set; }

        public DbSet<AuthorityEntity> Authorities { get; set; }

        public DbSet<AuthorityGroupEntity> AuthorityGroups { get; set; }

        public DbSet<AuthorityGroupDetailEntity> AuthorityGroupDetails { get; set; }

        public DbSet<ShipmentInboundExceptionEntity> ShipmentInboundExceptions { get; set; }

        public DbSet<ShipmentInboundExceptionReasonEntity> ShipmentInboundExceptionReasons { get; set; }

        public DbSet<ShipmentInboundEditHistoryEntity> ShipmentInboundEditHistories { get; set; }

        /// <summary>貨件來源主檔。</summary>
        public DbSet<ShipmentInboundSourceTypeEntity> ShipmentInboundSourceTypes { get; set; }

        public DbSet<FeeMasterTestEntity> FeeMasterTests { get; set; }

        public DbSet<ShipmentInboundLocationHistoryEntity> ShipmentInboundLocationHistories { get; set; }

        public DbSet<FeeMasterEntity> FeeMasters { get; set; }

        public DbSet<PdtScanCargoUploadEntity> PdtScanCargoUploads { get; set; }

        /// <summary>空運申請拆袋資料。</summary>
        public DbSet<B6fUnpackingUploadEntity> B6fUnpackingUploads { get; set; }

        /// <summary>PDT 拆袋掃描紀錄。</summary>
        public DbSet<PdtUnpackingEntity> PdtUnpackings { get; set; }

        public DbSet<SjlShippingDataEntity> SjlShippingDatas { get; set; }

        public DbSet<FeeMasterCodEntity> FeeMasterCods { get; set; }

        public DbSet<FeeMasterDetailEntity> FeeMasterDetails { get; set; }

        public DbSet<FeeMasterLogEntity> FeeMasterLogs { get; set; }

        public DbSet<FeeMasterModifyEntity> FeeMasterModifies { get; set; }

        public DbSet<CustomerMasterEntity> CustomerMasters { get; set; }

        public DbSet<CustomerSpecialEntity> CustomerSpecials { get; set; }

        public DbSet<BatchSearchCargo2Entity> BatchSearchCargo2s { get; set; }

        public DbSet<SeaTaxUploadEntity> SeaTaxUploads { get; set; }

        public DbSet<SeaManifestUploadEntity> SeaManifestUploads { get; set; }

        /// <summary>
        /// 上傳拆櫃紀錄的主號拆櫃日期。
        /// </summary>
        public DbSet<SeaUnboxingRecordEntity> SeaUnboxingRecords { get; set; }

        public DbSet<SeaShenzhenOriginalEntity> SeaShenzhenOriginals { get; set; }

        /// <summary>新遞託運主號的清關日期。</summary>
        public DbSet<SeaShenzhenClearanceDateEntity> SeaShenzhenClearanceDates { get; set; }

        public DbSet<SeaShenzhenTrackingNoRangeEntity> SeaShenzhenTrackingNoRanges { get; set; }

        public DbSet<SeaShenzhenHctSendLogEntity> SeaShenzhenHctSendLogs { get; set; }

        /// <summary>
        /// 新遞物流貨號的新竹物流貨況。
        /// </summary>
        public DbSet<SeaShenzhenHctTrackingEntity> SeaShenzhenHctTrackings { get; set; }

        /// <summary>
        /// 新遞物流貨號的新竹物流配送狀態。
        /// </summary>
        public DbSet<SeaShenzhenHctDeliveryEntity> SeaShenzhenHctDeliveries { get; set; }

        /// <summary>
        /// 新遞代收貨款人工調整紀錄。
        /// </summary>
        public DbSet<SeaShenzhenCodAdjustmentLogEntity> SeaShenzhenCodAdjustmentLogs { get; set; }

        public DbSet<ShenzhenFeeMasterEntity> ShenzhenFeeMasters { get; set; }

        public DbSet<ShenzhenFeeMasterManualToDlvCodEntity> ShenzhenFeeMasterManualToDlvCods { get; set; }

        /// <summary>
        /// 新遞貨件轉棧板配送紀錄。
        /// </summary>
        public DbSet<SeaShenzhenPalletDeliveryEntity> SeaShenzhenPalletDeliveries { get; set; }

        /// <summary>
        /// 新竹物流向捷豐請款的新遞貨件明細。
        /// </summary>
        public DbSet<SeaShenzhenHctBillEntity> SeaShenzhenHctBills { get; set; }

        public DbSet<ErrorOrderSendEntity> ErrorOrderSends { get; set; }

        public DbSet<ErrorOrderSendDetailEntity> ErrorOrderSendDetails { get; set; }

        public DbSet<ErrorOrderSmsMessageEntity> ErrorOrderSmsMessages { get; set; }

        public DbSet<LineGroupEntity> LineGroups { get; set; }

        public DbSet<ScanCargoArrivalTimeEntity> ScanCargoArrivalTimes { get; set; }

        public DbSet<CargoSignReceiptEntity> CargoSignReceipts { get; set; }

        public DbSet<A03B6FUploadEntity> A03B6FUploads { get; set; }

        /// <summary>
        /// 貨物處理紀錄，供匯入流程投影查重使用。
        /// </summary>
        public DbSet<ProcessEntity> Processes { get; set; }

        public DbSet<SeaClearanceCustomerEntity> SeaClearanceCustomers { get; set; }

        public DbSet<SeaClearanceCustTaxPaymentEntity> SeaClearanceCustTaxPayments { get; set; }

        public DbSet<SeaClearanceSjlTaxPaymentEntity> SeaClearanceSjlTaxPayments { get; set; }

        public DbSet<TelegramGroupEntity> TelegramGroups { get; set; }

        public DbSet<StepEntity> Steps { get; set; }

        public DbSet<StepConditionEntity> StepConditions { get; set; }

        public DbSet<StepDetailEntity> StepDetails { get; set; }

        public DbSet<UserAuthorityGroupEntity> UserAuthorityGroups { get; set; }

        public DbSet<UserMasterEntity> UserMasters { get; set; }

        public DbSet<ReconciliationInvoiceEntity> ReconciliationInvoices { get; set; }

        public DbSet<ReconciliationAirEntity> ReconciliationAirs { get; set; }

        public DbSet<ReconciliationCustomerGroupEntity> ReconciliationCustomerGroups { get; set; }

        public DbSet<ReconciliationCustomerGroupDetailEntity> ReconciliationCustomerGroupDetails { get; set; }

        public DbSet<ReconciliationIncludeTaxFormatEntity> ReconciliationIncludeTaxFormats { get; set; }

        public DbSet<ReconciliationIncludeTaxFormatColumnEntity> ReconciliationIncludeTaxFormatColumns { get; set; }

        public DbSet<ReconciliationLogisticsEntity> ReconciliationLogistics { get; set; }

        public DbSet<FeeMasterDlvInvModifyEntity> FeeMasterDlvInvModifies { get; set; }

        public DbSet<FeeMasterCustomerModifyEntity> FeeMasterCustomerModifies { get; set; }

        public DbSet<FeeMasterDetailModifyLogEntity> FeeMasterDetailModifyLogs { get; set; }

        /// <summary>客戶運價（應收費用）主檔。</summary>
        public DbSet<CustomerFreightPriceEntity> CustomerFreightPrices { get; set; }

        /// <summary>客戶運價（應收費用）明細。</summary>
        public DbSet<CustomerFreightPriceDetailEntity> CustomerFreightPriceDetails { get; set; }

        /// <summary>客戶的作業服務費百分比。</summary>
        public DbSet<CustomerServiceFeeEntity> CustomerServiceFees { get; set; }

        /// <summary>客戶的代收貨款手續費。</summary>
        public DbSet<CustomerCodFeeEntity> CustomerCodFees { get; set; }

        /// <summary>客戶的櫃務費。</summary>
        public DbSet<CustomerContainerFeeEntity> CustomerContainerFees { get; set; }

        /// <summary>捷利通知新竹物流收退貨資料。</summary>
        public DbSet<SjlReturnNoticeEntity> SjlReturnNotices { get; set; }

        /// <summary>回傳給捷利的入庫、出庫與取消出庫通知。</summary>
        public DbSet<SjlWarehouseNoticeEntity> SjlWarehouseNotices { get; set; }

        /// <summary>TaxPortalApi 登入帳號。</summary>
        public DbSet<TaxPortalUserEntity> TaxPortalUsers { get; set; }

        /// <summary>TaxPortalApi 帳號可查詢的客戶。</summary>
        public DbSet<TaxPortalCustomerEntity> TaxPortalCustomers { get; set; }

        /// <summary>稅單 PDF 在 FTP 的位置。</summary>
        public DbSet<ClearanceTaxPdfEntity> ClearanceTaxPdfs { get; set; }

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            // 與 EF6 的預設相同。資料表類別有標示精確度時以類別為準。
            configurationBuilder.Properties<decimal>().HavePrecision(18, 2);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // EF Core 的複合主鍵不能只用 [Key] 標示，順序與類別的 Column Order 相同。
            modelBuilder.Entity<AuthorityGroupDetailEntity>().HasKey(item => new { item.AuthorityGroupId, item.AuthorityId });
            modelBuilder.Entity<B6fUnpackingUploadEntity>().HasKey(item => new { item.MainNumber, item.BagNo, item.TrackingNo });
            modelBuilder.Entity<BatchSearchCargo2Entity>().HasKey(item => new { item.TrackingNo, item.UploadTime, item.UploadOpe });
            modelBuilder.Entity<CustomerSpecialEntity>().HasKey(item => new { item.TranType, item.CustName, item.Phone });
            modelBuilder.Entity<FeeMasterLogEntity>().HasKey(item => new { item.Id, item.InsTime });
            modelBuilder.Entity<FeeMasterModifyEntity>().HasKey(item => new { item.ModifyDataDate, item.Id });
            modelBuilder.Entity<PdtUnpackingEntity>().HasKey(item => new { item.Api, item.BagNo, item.UploadOpe, item.UploadTime });
            modelBuilder.Entity<ProcessEntity>().HasKey(item => new { item.DlvInv, item.ProcessType });
            modelBuilder.Entity<SeaClearanceDetailOriginalMappingEntity>().HasKey(item => new { item.SeaClearanceDetailId, item.SeaOrderOriginalId });
            modelBuilder.Entity<SeaManifestUploadEntity>().HasKey(item => new { item.MainNumber, item.BlNo });
            // 資料表沒有主鍵，報單號碼可能是空的；設成主鍵時 EF Core 讀到空值會讓整批查詢失敗。
            modelBuilder.Entity<SeaTaxUploadEntity>().HasNoKey();

            modelBuilder.ApplyExistingTableRules();
        }
    }
}
