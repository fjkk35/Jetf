using System.Data.Entity;

namespace Service.Data
{
    public class JetfDbContext : DbContext
    {
        static JetfDbContext()
        {
            Database.SetInitializer<JetfDbContext>(null);
        }

        /// <summary>建立這個 DbContext 使用的連線設定，供需要獨立連線的服務使用。</summary>
        public JetfConnectionFactory Connections { get; }

        public JetfDbContext(JetfConnectionFactory connections)
            : base(connections.CreateConnection(), contextOwnsConnection: true)
        {
            Connections = connections;
            Configuration.ProxyCreationEnabled = false;
            Configuration.LazyLoadingEnabled = false;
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

        public DbSet<FeeMasterTestEntity> FeeMasterTests { get; set; }

        public DbSet<ShipmentInboundLocationHistoryEntity> ShipmentInboundLocationHistories { get; set; }

        public DbSet<FeeMasterEntity> FeeMasters { get; set; }

        public DbSet<PdtScanCargoUploadEntity> PdtScanCargoUploads { get; set; }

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
    }
}
