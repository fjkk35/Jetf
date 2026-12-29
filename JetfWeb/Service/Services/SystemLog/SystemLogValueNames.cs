using Service.EnumTax;
using Service.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Service.Services.SystemLog
{
    /// <summary>
    /// 把紀錄中畫面送出的代號換成畫面上看到的名稱。固定的選項直接換成中文；選項存在資料庫時，告訴 AI 到哪張資料表查名稱。
    /// 名稱的寫法：「欄位」代表所有功能，「Controller/欄位」或「Controller/Action/欄位」代表特定功能，範圍小的優先。
    /// </summary>
    public static class SystemLogValueNames
    {
        /// <summary>使用列舉的選項，名稱取自列舉的 Description。</summary>
        private static readonly Dictionary<string, Type> Enums = new Dictionary<string, Type>(StringComparer.OrdinalIgnoreCase)
        {
            ["TaxType"] = typeof(SeaTaxType),
            ["CollectionType"] = typeof(ReceivableCollectionType),
            ["CptStatus"] = typeof(CptStatusEnum),
            ["PostEntry"] = typeof(PostEntryType),
            ["TaxPayment"] = typeof(TaxPaymentType),
            ["TaxPaymentType"] = typeof(TaxPaymentType),
            ["CustType"] = typeof(CustomerType),
            ["ProcessType"] = typeof(ShipmentInboundProcessType),
            ["ProcessTransNo"] = typeof(ShipmentInboundProcessTransNo),
            ["FreightPayerNo"] = typeof(ShipmentInboundFreightPayerNo),
            ["WarehouseProcessType"] = typeof(WarehouseProcessType),
            ["SourceType"] = typeof(ShipmentInboundSourceType),
            ["HctSendStatus"] = typeof(SeaShenzhenHctSendStatus),
            ["DateType"] = typeof(DateType),
            ["Cargo/ProcessType"] = typeof(CargoProcessType),
            ["SearchCargo/process_type"] = typeof(CargoProcessType),
            ["BatchUploadProcess/Status"] = typeof(ProcessStatus),
            ["CustomerFreightPrice/Area"] = typeof(FreightArea),
            ["CustomerFreightPrice/BillingType"] = typeof(FreightBillingType),
            ["CustomerFreightPrice/JobType"] = typeof(FreightJobType),
            ["CustomerFreightPrice/Supplier"] = typeof(FreightSupplier),
            ["CustomerFreightPrice/WeightRounding"] = typeof(FreightWeightRounding),
            ["CptStatusReport/DataType"] = typeof(DataTypeEnum),
            ["CptTradeVan/source"] = typeof(CptTradeVanEnum),
            ["CainiaoFamilyTax/Customer"] = typeof(EtlFamilyTax),
            ["SevenElevenEtlTax/Customer"] = typeof(EtlSevenElevenTax),
            ["Receivable/Status"] = typeof(ReceivableStatus),
            ["ReceivableCod/Status"] = typeof(ReceivableStatus),
            ["ReconciliationCustomerGroup/Type"] = typeof(CustomerType),
            ["ReconciliationLogistics/Company"] = typeof(ReconciliationLogisticsCompany),
            ["ReconciliationLogistics/Status"] = typeof(ReconciliationLogisticsResultStatus),
            ["SeaClearance/field"] = typeof(SeaClearanceEditField),
            ["SeaClearance/Type"] = typeof(SeaWarehouseType),
            ["SeaShenzhenFeeQuery/DataType"] = typeof(SeaShenzhenTaxDataType),
            ["SeaShenzhenFeeQuery/IncludeTax"] = typeof(ShenzhenTaxPayment),
            ["SeaShenzhenOriginalQuery/DataType"] = typeof(SeaShenzhenTaxDataType),
            ["SeaShenzhenOriginalQuery/TaxPayment"] = typeof(ShenzhenTaxPayment),
            ["SeaUnreceivedOrder/DataType"] = typeof(SeaErrorReportEnum),
            ["ShortOverUnload/format"] = typeof(ShortOverUnloadDataSource),
            ["WorkDay/type"] = typeof(DateType)
        };

        private static readonly Dictionary<string, string> AuthorizationFormTypes = Options(("1", "收到正本"), ("2", "寄文件"));

        /// <summary>沒有列舉或列舉沒有中文的選項，名稱和畫面一致。</summary>
        private static readonly Dictionary<string, Dictionary<string, string>> Fixed = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase)
        {
            ["source"] = Options(("SEA", "海運"), ("ETL", "空運")),
            ["timeBetween"] = Options(("1", "前一天22:00-當日08:00"), ("2", "當日08:00-當日16:00"), ("3", "當日21:00-當日22:00")),
            ["QueryApiType"] = Options(("X4", "預先委任確認查詢(X4)"), ("Simple", "預先委任確認查詢(簡易)")),
            ["Cargo/Finish"] = Options(("Y", "結案"), ("N", "未結案")),
            ["Customer/IncludeTax"] = Options(("Y", "包稅"), ("N", "不包稅"), ("D", "收客匯款"), ("C", "客戶付款")),
            ["DownloadIncludeTax/source"] = Options(("1", "海運"), ("3", "空運")),
            ["DownloadNoIncludeTax/source"] = Options(("1", "空快稅金-回桃園倉庫明細表")),
            ["EtlCustomerWorkLoadReport/custTypeId"] = Options(("1", "博豐"), ("2", "蝦皮")),
            ["Importer/type"] = Options(("Phone", "手機"), ("ImporterId", "身份證")),
            ["ReconciliationIncludeTaxFormat/SourceType"] = Options(("0", "資料欄位"), ("Field", "資料欄位"), ("1", "固定值"), ("Constant", "固定值")),
            ["SearchCargo/SearchType"] = Options(("trackingNo", "分提單號"), ("invoice", "物流貨號"), ("phone", "手機"), ("fieldX", "客戶外箱號"), ("cainiaoFieldX", "客戶外箱號(菜鳥)"), ("orderNo", "客戶訂單號")),
            ["SeaClearance/GetAuthorizationFormHistory/type"] = AuthorizationFormTypes,
            ["SeaClearance/GetDetailAuthorizationForms/type"] = AuthorizationFormTypes,
            ["SeaClearance/UpdateDetailAuthorizationForms/type"] = AuthorizationFormTypes,
            ["Upload/column"] = Options(("TrackingNo", "分提單號"), ("JetfSerial", "物流貨號"))
        };

        private static readonly (string Table, string Column) SeaClearanceDetail = ("jetf.SeaClearanceDetail", "分提單號 TrackingNo");
        private static readonly (string Table, string Column) ShipmentInbound = ("jetf.ShipmentInbound", "分提單號 TrackingNo");
        private static readonly (string Table, string Column) CustomsBroker = ("jetf.CustomsBroker", "報驗公司 Name");
        private static readonly (string Table, string Column) SmsMessage = ("jetf.ErrorOrderSmsMessage", "罐頭簡訊名稱 Name");
        private static readonly (string Table, string Column) TaxFormat = ("jetf.ReconciliationIncludeTaxFormat", "格式名稱 FormatName");
        private static readonly (string Table, string Column) Step = ("jetf.Step", "步驟 StepName");
        private static readonly (string Table, string Column) AbnormalState = ("jetf.AbnormalState", "異常狀態 AbnormalStateName");
        private static readonly (string Table, string Column) ApprovalCategory = ("jetf.ApprovalCategory", "簽審類別 CategoryName");
        private static readonly (string Table, string Column) AuthorizationForm = ("jetf.AuthorizationForm", "文件名稱 FormName");

        /// <summary>選項或資料存在資料庫：以 Id 對應的資料表與名稱欄位。只列 AI 可以查詢的資料表。</summary>
        private static readonly Dictionary<string, (string Table, string Column)> Lookups = new Dictionary<string, (string Table, string Column)>(StringComparer.OrdinalIgnoreCase)
        {
            ["taxTimeId"] = ("jetf.TaxTime", "稅金時間 TaxTime"),
            ["taxTimeIds"] = ("jetf.TaxTime", "稅金時間 TaxTime"),
            ["stepId"] = Step,
            ["stepDetailIds"] = ("jetf.StepDetail", "步驟項目 StepDetailName"),
            ["abnormalStateId"] = AbnormalState,
            ["abnormalStateDetailIds"] = ("jetf.AbnormalStateDetail", "異常狀態項目 AbnormalStateDetailName"),
            ["categoryIds"] = ApprovalCategory,
            ["formIds"] = AuthorizationForm,
            ["WorkAreaId"] = ("jetf.WorkArea", "地區 AreaName"),
            ["CustomsBrokerId"] = CustomsBroker,
            ["FormatId"] = TaxFormat,
            ["SmsMessageId"] = SmsMessage,
            ["groupId"] = ("jetf.CustomerGroup", "客戶群組 GroupName"),
            ["seaClearanceDetailId"] = SeaClearanceDetail,
            ["SeaClearanceDetailIds"] = SeaClearanceDetail,
            ["SeaClearanceId"] = ("jetf.SeaClearance", "上傳檔名 FileName"),
            ["shipmentInboundId"] = ShipmentInbound,
            ["SjlShippingDataId"] = ("jetf.SjlShippingData", "運送編號 JetfSerial"),
            ["SjlShippingDataIds"] = ("jetf.SjlShippingData", "運送編號 JetfSerial"),
            ["AbnormalState/id"] = AbnormalState,
            ["ApprovalCategory/id"] = ApprovalCategory,
            ["AuthorizationForm/id"] = AuthorizationForm,
            ["Customer/id"] = ("jetf.customer_master", "客戶 CUSTOMER、派件公司 TRANS_NAME"),
            ["CustomsBroker/id"] = CustomsBroker,
            ["ErrorOrderSend/id"] = ("jetf.ErrorOrderSend", "上傳檔名 FileName"),
            ["ErrorOrderSmsMessage/id"] = SmsMessage,
            ["ReconciliationCustomerGroup/id"] = ("jetf.ReconciliationCustomerGroup", "群組名稱 GroupName"),
            ["ReconciliationIncludeTaxFormat/id"] = TaxFormat,
            ["SeaClearance/id"] = SeaClearanceDetail,
            ["ShipmentInboundProcess/id"] = ShipmentInbound,
            ["ShipmentInboundProcessStage/id"] = ("jetf.ShipmentInboundProcessStage", "分提單號 TrackingNo"),
            ["ShipmentInboundRecord/id"] = ShipmentInbound,
            ["Step/id"] = Step
        };

        /// <summary>對照用到的資料表，供測試確認 AI 可以查詢。</summary>
        public static IEnumerable<string> LookupTables => Lookups.Values.Select(lookup => lookup.Table).Distinct();

        /// <summary>所有對照的名稱，供測試確認欄位存在。</summary>
        public static IEnumerable<string> Keys => Enums.Keys.Concat(Fixed.Keys).Concat(Lookups.Keys);

        /// <summary>取得固定選項的中文名稱；不是固定選項或沒有這個值時為 null。</summary>
        public static string Find(string path, string name, string value)
        {
            if (string.IsNullOrEmpty(value)) return null;

            foreach (var key in KeysOf(path, name))
            {
                if (Fixed.TryGetValue(key, out var options)) return options.TryGetValue(value, out var text) ? text : null;
                if (Enums.TryGetValue(key, out var type)) return Enum.TryParse(type, value, true, out var option) && Enum.IsDefined(type, option) ? ((Enum)option).ToDescription() : null;
            }

            return null;
        }

        /// <summary>選項存在資料庫時，說明到哪張資料表查名稱；沒有對照時為 null。</summary>
        public static string FindLookup(string path, string name)
        {
            foreach (var key in KeysOf(path, name))
            {
                if (Lookups.TryGetValue(key, out var lookup)) return $"{name} 是 {lookup.Table.Replace(".", ".dbo.")} 的 Id（{lookup.Column}）";
            }

            return null;
        }

        /// <summary>由小到大的範圍。網站放在子目錄時，路徑前面會多一段，所以每一段都當作 Controller 比對。</summary>
        private static IEnumerable<string> KeysOf(string path, string name)
        {
            var parts = (path ?? string.Empty).Split('/', StringSplitOptions.RemoveEmptyEntries);
            for (var i = 0; i + 1 < parts.Length; i++) yield return $"{parts[i]}/{parts[i + 1]}/{name}";
            foreach (var part in parts) yield return $"{part}/{name}";
            yield return name;
        }

        private static Dictionary<string, string> Options(params (string Value, string Text)[] options)
            => options.ToDictionary(option => option.Value, option => option.Text, StringComparer.OrdinalIgnoreCase);
    }
}
