using System;
using System.Collections.Generic;

namespace Service.Tests.Sampled
{
    /// <summary>以範例資料記錄結果的方法清單。只列出不連線資料庫、不呼叫外部網站，且結果不受目前時間影響的方法。</summary>
    internal static class SampledMethods
    {
        /// <summary>服務型別完整名稱與方法名稱。</summary>
        public static readonly Dictionary<string, string[]> ByService = new Dictionary<string, string[]>
        {
            ["Service.Services.AiAssistant.AiAssistantService"] = Names(
                "BuildResult ParseEffort Fail"),
            ["Service.Services.AiAssistant.AiAssistantTools"] = Names(
                "ToDisplayColumnName FormatSchema FormatType"),
            ["Service.Services.AiAssistant.AiEntityDocumentation"] = Names(
                "Find FindColumnSummary GetSummary"),
            ["Service.Services.AiAssistant.AiKnowledgeBaseService"] = Names(
                "GetAccess ListFiles ReadFunctions FilterContent ParseCodes IsKnownCode SplitList ReadSummary"),
            ["Service.Services.AiAssistant.AiPersonalData"] = Names(
                "IsPersonalColumn"),
            ["Service.Services.AiAssistant.AiPersonalDataMasker"] = Names(
                "Mask Unmask ResolveForSql Replace GetToken DigitsOnly"),
            ["Service.Services.AiAssistant.AiReadOnlyProcedures"] = Names(
                "IsAllowed ContainsPersonalData Names"),
            ["Service.Services.AiAssistant.AiSchemaService"] = Names(
                "NormalizeDatabase ApplyEntitySummaries SearchEntitySummaries Contains BuildMatchKey EscapeLike"),
            ["Service.Services.AiAssistant.AiSqlQueryService"] = Names(
                "FormatValue"),
            ["Service.Services.AiAssistant.AiSqlQueryValidator"] = Names(
                "Validate Reject"),
            ["Service.Services.AirMainComparison.AirMainComparisonService"] = Names(
                "ReadUploadData CreateHighlightStyle ReadUploadDetailRows ReadUploadSummaryRows FindUploadHeader GetTransNameByTransNo",
                "AddKnownValue FilterInvalidMultiPieceRows SplitMultiPieceHwbs GetZzzaReceivedRows GetZzzaGciRows GetZzzaRemark",
                "IsZzzaRemark IsZzzaUploadRow GetAirDetainStatus FormatAirDetainModel ContainsB6FReason GetUploadTransNameCount",
                "GetNotGciTransNameCount ParseCountOrOne BuildTransNameSummary IsSameTransName NormalizeTransName",
                "ParseUploadTransmissionTime GetPlinkErrorReasons CreateBlankCells"),
            ["Service.Services.AirMainComparison.AirMainValueParser"] = Names(
                "ParseInt"),
            ["Service.Services.Authority.AuthorityService"] = Names(
                "GetPartnerOptions"),
            ["Service.Services.BatchSearchCargo2.BatchSearchCargo2Service"] = Names(
                "ParseTrackingNos CreateDateCell GetSignOutStatus"),
            ["Service.Services.BatchSearchShenzhenCargo.BatchSearchShenzhenCargoService"] = Names(
                "ExportExcel"),
            ["Service.Services.BatchSearchTax.BatchSearchTaxService"] = Names(
                "ExportExcel ToDecimal BuildCompositeKey"),
            ["Service.Services.BatchUploadProcess.BusinessRegistryService"] = Names(
                "GetExecl"),
            ["Service.Services.CargoService"] = Names(
                "ProcessReport GetProcessClearanceDic"),
            ["Service.Services.CoupangReportForm.CoupangReportFormService"] = Names(
                "GetReportSheets FindHeader FillRows ApplyRows NormalizeHeader"),
            ["Service.Services.CustomerService"] = Names(
                "CreateExcelWorkbook"),
            ["Service.Services.CustomerTaxCalculate.CustomerTaxCalculateService"] = Names(
                "CreateSingleExcel CreateTaxDifferenceExcel CalculateTaxDifference CalculateDifferenceAmounts"),
            ["Service.Services.CustomerTaxStatistics.CustomerTaxStatisticsService"] = Names(
                "ExportExcel CreateTaxStatisticsExcel CalculateTaxDifference ParseDataDate"),
            ["Service.Services.DeliveryAssistant.DeliveryAssistantService"] = Names(
                "ParseDecimal ParseDateTime BuildExcel"),
            ["Service.Services.DownloadEtlNew.DownloadEtlNewService"] = Names(
                "CreateFeeMasterDraft ApplyReportCompanyInfo ApplyReportCustomerName FindCustomerMaster GetMatchedTaxes FindBestOriginal",
                "CreateFeeMasterEntity ApplyDraftToEntity ApplyTaxRule CreateFeeMasterDetailRows ApplyMastercardTaxRule",
                "ApplySpecifiedRecipientRule CreateSpecialTaxDetailRows CreateRegularDetailRow CreateFeeMasterDetailRow",
                "CreateFeeMasterDetailEntity IsSpecialEtlCustomer ContainsSpecifiedRecipient ContainsMastercardRecipient CalculateTaxP",
                "CalculateTaxN CalculateTaxC CalculateTaxD CalculateTaxY ApplyTaxData TryBuildDateRange BuildCompositeKey PadCustomerCode",
                "NormalizeText ToInt ToNullableInt NormalizeSpecialPhone ToNarrowPhone"),
            ["Service.Services.DownloadIncludeTax.DownloadIncludeTaxService"] = Names(
                "Export ValidateRequest RemoveAirMakelistDuplicates CreateWorkbook"),
            ["Service.Services.DownloadNoIncludeTax.DownloadNoIncludeTaxService"] = Names(
                "Export FindCustomer FindOriginals MapRow CreateWorkbookBytes CreateUniqueSheetName PadLeft BuildKey ParseInt"),
            ["Service.Services.DownloadSeaNew.DownloadSeaNewService"] = Names(
                "GetNormalExport GetErrorExport GetSpecialDExport GetSpecialCExport BuildExportResult GetSeaReport CreateWorkbookBytes",
                "GetSeaWorkbook GetSeaSpecialWorkbook MapReportItem ParseInt GetCompany GetRemark BuildNormalFileName BuildErrorFileName",
                "BuildSpecialDFileName BuildSpecialCFileName TryGetDataDate BuildCompositeKey"),
            ["Service.Services.DropDownListService"] = Names(
                "GetEtlTaxTypeList GetSeaTaxTypeList GetSeaWarehouseTypeList GetPostEntryTypeList GetTaxPaymentTypeList",
                "GetCptTradeVanEnumList"),
            ["Service.Services.EtlClearanceDetails.EtlClearanceDetailsService"] = Names(
                "GetManifestList GetManifestXList GetManifestGList GetAllManifestList"),
            ["Service.Services.EtlCustomerWorkLoadReport.EtlCustomerWorkLoadReportService"] = Names(
                "GetSignOutDateList GetSignOutTimeList GetArrivalTimeList CalculateCustWorkLoadDetailsData",
                "CreateCustWorkLoadReportSheetHeader CreateCustWorkLoadDetailsSheetHeader WriteBatchDataWithFallback GetBatchTimeText",
                "WriteDataToCustWorkLoadDetailsSheet FormatDateTime FormatWarehouseTimeLabel"),
            ["Service.Services.EtlErrorWork.EtlErrorWorkService"] = Names(
                "AddErrorCodeRow GetColumnLetter"),
            ["Service.Services.ExportClearanceService"] = Names(
                "FormatDateCellValue FormatTimeCellValue FormatDateTimeCellValue"),
            ["Service.Services.FlightArrivalUpload.FlightArrivalUploadNameComparer"] = Names(
                "Equals GetHashCode"),
            ["Service.Services.FlightArrivalUpload.FlightArrivalUploadService"] = Names(
                "ArrivalNullableValue ReadA03 ReadB6F ReadArrivals ValidateArrivalDates"),
            ["Service.Services.GlobalService"] = Names(
                "GetTaxType"),
            ["Service.Services.InvoiceNew.InvoiceNewService"] = Names(
                "GenerateInvoiceWorkNewExcel"),
            ["Service.Services.Job.FeeMasterCodJob.FeeMasterCodJobService"] = Names(
                "DeduplicateAirRows DeduplicateSeaRows IsPreferredRow IsValidAirRow IsValidSeaRow BuildKey NormalizeKeyPart"),
            ["Service.Services.Job.IncomeJob.IncomeReportRenderer"] = Names(
                "GetMergedCells"),
            ["Service.Services.Job.SeaShenzhenHctTrackingJob.SeaShenzhenHctTrackingJobService"] = Names(
                "IsClosed"),
            ["Service.Services.Job.ShipmentInboundProcessStageTransferJob.ShipmentInboundProcessStageTransferJobService"] = Names(
                "ApplyStageValues NormalizeStageFee NormalizeHistoryText GetProcessTypeText GetProcessTransNoText GetFreightPayerNoText",
                "GetDateText BuildLogMessage"),
            ["Service.Services.Job.SjlJob.SjlJobService"] = Names(
                "IsTokenSuccess BuildTokenFailureResult BuildTaxExecutionResult EncodeBase64Json FormatRequestDateTime"),
            ["Service.Services.MainTaxSearch.MainTaxSearchService"] = Names(
                "ExportExcel"),
            ["Service.Services.PdtScanCargoArrivalTime.PdtScanCargoArrivalTimeService"] = Names(
                "NeedValidateTransArrivalTime CreateStringListTable ToDetails"),
            ["Service.Services.Receivable.ReceivableService"] = Names(
                "Search ExportExcel IsAirSource GetAmount CreateModifyLog AddModifyLogIfChanged ParseDate CreateExcelWorkbook",
                "CreateUniqueSheetName"),
            ["Service.Services.ReceivableCod.ReceivableCodService"] = Names(
                "Search ExportExcel BuildListItems GetSourceName ParseDate CreateExcelWorkbook"),
            ["Service.Services.ReconciliationAir.ReconciliationAirService"] = Names(
                "TryGetHeaderColumnIndex IsUploadHeader BuildColumnIndex GetCellByName GetFieldByName IsTact IsFtz IsExcelExtension",
                "GetFileTypeErrorMessage NormalizeRow RemoveSingleQuotes IsEmptyRow ValidateRows SetTaxAmount IsImportTaxItem",
                "IsBusinessTaxItem"),
            ["Service.Services.ReconciliationCustomer.ReconciliationCustomerService"] = Names(
                "Search ParseDlvInvs"),
            ["Service.Services.ReconciliationCustomerGroup.ReconciliationCustomerGroupService"] = Names(
                "NormalizeType GetTypeName FormatCustomer NormalizeAndValidateRequest"),
            ["Service.Services.ReconciliationCustomerSelection.ReconciliationCustomerSelectionService"] = Names(
                "NormalizeCustomerOptions"),
            ["Service.Services.ReconciliationIncludeTaxDownload.ReconciliationIncludeTaxDownloadService"] = Names(
                "GetFileGroupKey GetFileGroupName CreateExcelBytes CreateZipBytes CreateExcelFileName CreateUniqueExcelFileName",
                "SanitizeFileName IsReconciliationAirSource GetFieldValue ValidateRequest"),
            ["Service.Services.ReconciliationIncludeTaxFormat.ReconciliationIncludeTaxFormatService"] = Names(
                "GetFieldOptions ToColumnRequest ValidateRequest"),
            ["Service.Services.ReconciliationInvoice.ReconciliationInvoiceService"] = Names(
                "NormalizeRow IsEmptyRow ValidateRows ValidateDeleteRows AppendFailReason"),
            ["Service.Services.ReconciliationLogistics.ReconciliationLogisticsService"] = Names(
                "CreateComparisonExcel FindComparisonLogistics FindComparisonFeeMaster FindComparisonFeeMasterCod IsSameComparisonKey",
                "CreateComparisonWorkbook ExportExcel ParseRequiredAmount TryParseDecimal ValidateRequiredKeys ValidateRequiredDlvInv",
                "ValidateRequiredTrackingNo IsEmptyRow ValidateFileDuplicates GetDlvInvColumnName IsHctUploadFormat",
                "IsFeeMasterCodOnlyFormat GetRetryUploadFormat IsReconciliationAirSource CreateResultItem ConvertCashReceivable",
                "AddCashModifyLogIfChanged ApplyReceivedAmount CreateEntity CreateValidationFailureResponse AppendFailReason"),
            ["Service.Services.ReconciliationTaxCustomerAdjustment.ReconciliationTaxCustomerAdjustmentService"] = Names(
                "ExportTemplate GetColumnIndexes ValidateRows IsCustomerCodeValid IsAirSource GetCurrentUserId CreateLogEntities"),
            ["Service.Services.ReconciliationTaxDlvInvAdjustment.ReconciliationTaxDlvInvAdjustmentService"] = Names(
                "ExportTemplate GetColumnIndexes ValidateRows CreateLogEntities"),
            ["Service.Services.ScanCargoCustomerDiff.ScanCargoCustomerDiffService"] = Names(
                "GetClearanceInfoScanCargoDetailsSheet"),
            ["Service.Services.SeaClearanceDetailEditHistory.SeaClearanceDetailEditHistoryService"] = Names(
                "GetCurrentFieldValue"),
            ["Service.Services.SeaCustomerShippingDetails.SeaCustomerShippingDetailsService"] = Names(
                "Export GroupByJetfSerial CreateWorkbookBytes CreateICmsOrderWorkbookBytes GetICmsOrderColumnWidth GetColumnWidth",
                "GetCollectAmount GetExportGw"),
            ["Service.Services.SeaMainNumberShippingDetails.SeaMainNumberShippingDetailsService"] = Names(
                "ParseMainNumbers GroupByJetfSerial CreateWorkbookBytes CreateICmsOrderWorkbookBytes GetICmsOrderColumnWidth",
                "GetColumnWidth GetCollectAmount GetExportGw"),
            ["Service.Services.SeaShenzhenOriginal.SeaShenzhenClearanceDateService"] = Names(
                "ValidateDateRange"),
            ["Service.Services.SeaShenzhenOriginal.SeaShenzhenCodTransfer"] = Names(
                "CreateOriginalRow"),
            ["Service.Services.SeaShenzhenOriginal.SeaShenzhenFeeDownloadService"] = Names(
                "CreateFeeDownloadRow CreateCollectibleWorkbook GetRequiredDataDate GetCustomerName GetTaxPaymentDescription"),
            ["Service.Services.SeaShenzhenOriginal.SeaShenzhenFeeManualToDlvCodService"] = Names(
                "ExportTemplate GetHeaderMap GetCellValue AreAmountsBlank ParseAmount NullIfEmpty AddValidationError"),
            ["Service.Services.SeaShenzhenOriginal.SeaShenzhenFeeQueryService"] = Names(
                "GetData ExportExcel NullIfEmpty NormalizeDataDate FormatDataDate GetCustomerName GetTaxPaymentDisplay",
                "GetDataTypeDescription CreateWorkbook"),
            ["Service.Services.SeaShenzhenOriginal.SeaShenzhenFeeTransferService"] = Names(
                "ExportExceptionExcel CreateExceptionRow GetRequiredDataDate"),
            ["Service.Services.SeaShenzhenOriginal.SeaShenzhenFeeTransferShared"] = Names(
                "CreateTransferRow CalculateToDlvCod GetOriginalCod GetJetfSerialNumber"),
            ["Service.Services.SeaShenzhenOriginal.SeaShenzhenHctClient"] = Names(
                "IsSuccess BuildRequestItem ValidateRequestItem ExtractResponseJson BuildSoapEnvelope NormalizeText"),
            ["Service.Services.SeaShenzhenOriginal.SeaShenzhenOriginalService"] = Names(
                "GetHctSendStatus ParseHctRequestFields FormatJson GetHeaderMap ValidateUploadRows ApplyRow CalculateDlvGw",
                "AddValidationError GetCellValue IsEmptyRow ParseNullableDate ParseNullableInt ParseNullableDecimal NullIfEmpty",
                "ParseDateOnly GetTaxPaymentDescription"),
            ["Service.Services.SeaShenzhenOriginal.SeaShenzhenPalletDeliveryService"] = Names(
                "CreateShipmentRow CreateShipmentWorkbook ParseJetfSerials ParseFee ParseDateOnly NullIfEmpty GetTaxPaymentDescription"),
            ["Service.Services.SeaTaxGUpload.SeaTaxGUploadService"] = Names(
                "TryFindHeaderRow IsEmptyRow NormalizeSource ValidateRows"),
            ["Service.Services.SeaTaxUpload.SeaTaxUploadService"] = Names(
                "CreateErrorResponse NormalizeUploadBatchTime ApplyCustomerMasterValues NormalizeSeaTaxUpload CreateJoinedRow",
                "NormalizeUploadKeys BuildLookupKey ApplyTaxRule BuildMainFeeMasterRow CreateTaxCalculationInput",
                "CreateFeeMasterDetailRows CreateRegularDetailRow CreateCainiaoPDetailRows CreateFeeMasterDetailRow",
                "CreateFeeMasterDetailSourceRow ApplyCainiaoPTaxRule CreateFeeMasterModifyEntity CreateFeeMasterDstailEntity",
                "CreateSeaTaxUploadEntity NormalizeText ParseNullableInt ParseAmountOrZero NormalizeAmountTextOrZero ParseDateTime",
                "ToNullableIntText Truncate ConvertLanguage"),
            ["Service.Services.SeaUnboxingRecord.SeaUnboxingRecordService"] = Names(
                "ReadSeaUnboxingRecordSheet ReadSeaSiteCargoSheet ReadSeaShortCargoSheet GetRequiredSheet IsRowEmpty AddRequiredField",
                "BuildRequiredFieldMessage AddInvalidDateError IsValidDate TryParseDate"),
            ["Service.Services.SeaUnreceivedOrder.SeaUnreceivedOrderService"] = Names(
                "GetDespatchNameReportSheet"),
            ["Service.Services.SearchCargo.SearchCargoService"] = Names(
                "SearchCargo GetStatusDescription BuildPhoneCandidates MapAirCargoQueryRow MapSeaCargoQueryRow PadCustomerCode",
                "BuildCompositeKey FormatNullableNumber NormalizeSource"),
            ["Service.Services.SearchTax.SearchTaxService"] = Names(
                "CreateRow LookupValue BuildAirCustomerKey PadCustomerCode FormatDateTime"),
            ["Service.Services.SelectListService"] = Names(
                "GetEtlTaxTypeList GetTactReptileUrlList GetFtzReptileUrlList"),
            ["Service.Services.ShipmentInboundBatchImport.ShipmentInboundBatchImportService"] = Names(
                "ParseDate CheckDuplicateData ConvertSourceTypeToEnumValue"),
            ["Service.Services.ShipmentInboundCommon.ShipmentInboundExceptionImageStorageService"] = Names(
                "ReadAllBytes GetExtension IsSftpPath"),
            ["Service.Services.ShipmentInboundCommon.ShipmentInboundFeePolicy"] = Names(
                "CalculateStorageDays GetDailyStorageFee IsSpecialFeeCustomer CalculateInboundFee CalculateProcessFee NormalizeFee",
                "HasPositiveAmount"),
            ["Service.Services.ShipmentInboundCommon.ShipmentInboundTrackingNoService"] = Names(
                "ResetResolvedFields ParseAmountToInt"),
            ["Service.Services.ShipmentInboundExceptionRecord.ShipmentInboundExceptionRecordService"] = Names(
                "FillCustomerNames NormalizeRequest SplitLines CreateExcel BuildImageEntryName SanitizeZipSegment EnsureUniqueEntryName"),
            ["Service.Services.ShipmentInboundPick.ShipmentInboundPickService"] = Names(
                "CreatePickSheet CreateSelfPickupSheet CreateHctSheet CreateSevenElevenSheet CreatePostSheet GetTCatSenderInfo",
                "BuildHctRemark"),
            ["Service.Services.ShipmentInboundProcess.ShipmentInboundProcessService"] = Names(
                "NormalizeUpdateRequest ValidateUpdateRequest GetSourceTypeList ApplyFeePolicy CreateExcelWorkbook",
                "IsAllowedBatchProcessType GetExcelHeaderIndexes"),
            ["Service.Services.ShipmentInboundProcessStage.ShipmentInboundProcessStageService"] = Names(
                "ValidateAndNormalizeRequest NormalizeFieldsWithoutProcessType NormalizeFieldsByProcessType ValidateRequiredFields",
                "ParseSearchDate BuildStageModel"),
            ["Service.Services.ShipmentInboundRecord.HctTrackingQueryService"] = Names(
                "BuildRequestXml ParseResponseXml ParseWorkTime BuildUrl Encrypt Decrypt"),
            ["Service.Services.ShipmentInboundRecord.ShipmentInboundRecordService"] = Names(
                "GetSourceTypeList GetCustomerTypeCode NormalizeDataType GetCustomerDisplayText GetTransDisplayText"),
            ["Service.Services.ShipmentInboundReturnImport.ShipmentInboundReturnImportService"] = Names(
                "NormalizeDataType IsEmptyRow TryParseDate ResolveCustomerAndTransCodes ValidateData"),
            ["Service.Services.ShipmentInboundWarehouseCodImport.ShipmentInboundWarehouseCodImportService"] = Names(
                "TryFindHeaderRow ParseCc IsEmptyRow AppendFailReason"),
            ["Service.Services.ShipmentOutboundBatchImport.ShipmentOutboundBatchImportService"] = Names(
                "ParseDate IsCreateShipmentInboundFeeMasterCod IsUpdateFeeMasterOutboundTrackingNo"),
            ["Service.Services.ShortOverUnload.ShortOverUnloadService"] = Names(
                "IsSuccessful SetValues Cell SetDate CreateSheetName CreateStyles CreateFont Style"),
            ["Service.Services.ShortOverUnload.TaichungOverUnloadLayout"] = Names(
                "BlShape BlProperties BlMarker BlTransform Rich"),
            ["Service.Services.SjlBatchImport.SjlBatchImportService"] = Names(
                "GetHeaderMap ValidateUploadRows AddValidationError GetCellValue IsEmptyRow ParseNullableDate ParseNullableInt",
                "ParseNullableDecimal NullIfEmpty BuildSearchParameters ParseJetfSerialList"),
            ["Service.Services.SjlBilling.SjlBillingService"] = Names(
                "GetWorkbook ValidateRequest BuildExportRows GetEffectiveTransName ShouldIncludeTransName IsJtFamilyTransName",
                "ApplyMinimumCharge GroupRowsByAddressCharge CalculateExtraVolumeFee CalculateOverweightFee CreateWorkbook GetHeaders",
                "FormatDate FormatDateString ConvertNullableDecimal"),
            ["Service.Services.SjlTaxResponse.SjlTaxResponseService"] = Names(
                "NormalizeDeliveryNumbers IsTaxResponseSuccess BuildManualResultMessage"),
            ["Service.Services.Tax.TaxService"] = Names(
                "GetTaxP GetTaxN GetTaxC GetTaxD GetTaxY IsSeaSpecial NormalizePhone"),
            ["Service.Services.TaxJobService"] = Names(
                "BuildSeaTaxRequest BuildEtlTaxRequest GetTaxTypeName NormalizeCreatedOpe"),
            ["Service.Services.TaxPortalCustomerService.TaxPortalCustomerService"] = Names(
                "GetCustomerGroups ValidateCreateRequest ValidateUpdateRequest NormalizeCustCodes BuildCustomerSummary",
                "FormatCustomerDisplay"),
            ["Service.Services.TransferBagReport.TransferBagReportService"] = Names(
                "GetDateReportSheet GetCustomerReportSheet"),
            ["Service.Services.WorkDay.WorkDayService"] = Names(
                "GetDateType AddWorkDays"),
            ["Service.Services.WorkDayArea.WorkDayAreaService"] = Names(
                "GetDayOfWeekName"),
        };

        private static string[] Names(params string[] lines) =>
            string.Join(" ", lines).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
    }
}
