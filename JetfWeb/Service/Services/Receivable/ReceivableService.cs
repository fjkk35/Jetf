using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using Service.Data;
using Service.EnumTax;
using Service.Extensions;
using Service.Services.ReconciliationCustomerSelection;
using Service.Services.ReconciliationCustomerSelection.Domain;
using Service.Services.Receivable.Domain;
using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Service.Services.Receivable
{
    /// <summary>
    /// 應收未收明細查詢與匯出服務。
    /// </summary>
    public sealed class ReceivableService : _BaseService
    {
        private readonly ICurrentUser _currentUser;
        private readonly ReconciliationCustomerSelectionService _customerSelectionService;

        /// <summary>
        /// 建立應收未收明細服務。
        /// </summary>
        /// <param name="jetfDbContext">Jetf 資料庫內容。</param>
        /// <param name="dataCenterDbContext">DataCenter 資料庫內容。</param>
        /// <param name="customerSelectionService">共用客戶選擇服務。</param>
        /// <param name="currentUser">目前登入者資訊。</param>
        public ReceivableService(
            JetfDbContext jetfDbContext,
            DataCenterDbContext dataCenterDbContext,
            ReconciliationCustomerSelectionService customerSelectionService,
            ICurrentUser currentUser)
            : base(jetfDbContext, dataCenterDbContext)
        {
            _currentUser = currentUser;
            _customerSelectionService = customerSelectionService;
        }

        /// <summary>
        /// 分頁查詢應收未收明細。
        /// </summary>
        /// <param name="request">查詢條件。</param>
        /// <returns>分頁明細。</returns>
        public ReceivableQueryResponse Search(ReceivableQueryRequest request)
        {
            var page = request != null && request.Page > 0 ? request.Page : 1;
            var pageSize = request != null && request.PageSize > 0 ? request.PageSize : 20;
            pageSize = Math.Min(pageSize, 200);

            var query = BuildQuery(request);
            var totalCount = query.Count();
            var rows = ProjectRows(query
                    .OrderByDescending(x => x.FeeMaster.OutDateTime)
                    .ThenByDescending(x => x.Id)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize))
                .ToList();

            return new ReceivableQueryResponse
            {
                TotalCount = totalCount,
                Data = BuildListItems(rows)
            };
        }

        /// <summary>
        /// 修改應收未收明細的金額及未回收原因。
        /// </summary>
        /// <param name="request">修改內容。</param>
        /// <returns>修改結果。</returns>
        public ReceivableEditResult Update(ReceivableEditRequest request)
        {
            if (request == null || request.Id <= 0)
            {
                throw new ArgumentException("缺少有效的應收未收明細識別碼。");
            }

            var userId = _currentUser.UserId;
            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new InvalidOperationException("無法取得目前登入人員。");
            }

            var customerTax = GetAmount(request.CustomerTax, "跟廠商收");
            var transCod = GetAmount(request.TransCod, "跟派件收");
            var jetfPayment = GetAmount(request.JetfPayment, "捷豐支付");
            var ccfee = GetAmount(request.Ccfee, "報關費");
            var cod = GetAmount(request.Cod, "到付款");
            var fee = GetAmount(request.Fee, "手續費");
            var unreceivedReason = request.UnreceivedReason?.Trim();
            if (unreceivedReason?.Length > 500)
            {
                throw new ArgumentException("未回收原因不可超過 500 個字元。");
            }

            using (var transaction = JetfDb.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                var detail = JetfDb.FeeMasterDetails
                    .SingleOrDefault(x => x.Id == request.Id && x.FeeMaster.Download == "1");
                if (detail == null)
                {
                    throw new InvalidOperationException("查無應收未收明細，請重新查詢。");
                }

                var oldCustomerTax = detail.CustomerTax ?? 0;
                var oldTransCod = detail.TransCod ?? 0;
                var oldJetfPayment = detail.JetfPayment ?? 0;
                var oldCcfee = detail.Ccfee ?? 0;
                var oldCod = detail.Cod ?? 0;
                var oldFee = detail.Fee ?? 0;
                var originalCollectionTotal = (long)oldCustomerTax + oldTransCod + oldJetfPayment;
                var updatedCollectionTotal = (long)customerTax + transCod + jetfPayment;
                if (originalCollectionTotal != updatedCollectionTotal)
                {
                    throw new InvalidOperationException(
                        $"跟廠商收、跟派件收、捷豐支付合計必須與原始金額 {originalCollectionTotal:N0} 相同。");
                }

                var modifiedTime = DateTime.Now;
                detail.CustomerTax = customerTax;
                detail.TransCod = transCod;
                detail.JetfPayment = jetfPayment;
                detail.Ccfee = ccfee;
                detail.Cod = cod;
                detail.Fee = fee;
                detail.UnreceivedReason = unreceivedReason;

                var modifyLogs = new List<FeeMasterDetailModifyLogEntity>();
                AddModifyLogIfChanged(
                    modifyLogs, request.Id, "跟廠商收", oldCustomerTax, customerTax, userId, modifiedTime);
                AddModifyLogIfChanged(
                    modifyLogs, request.Id, "跟派件收", oldTransCod, transCod, userId, modifiedTime);
                AddModifyLogIfChanged(
                    modifyLogs, request.Id, "捷豐支付", oldJetfPayment, jetfPayment, userId, modifiedTime);
                AddModifyLogIfChanged(
                    modifyLogs, request.Id, "報關費", oldCcfee, ccfee, userId, modifiedTime);
                AddModifyLogIfChanged(
                    modifyLogs, request.Id, "到付款", oldCod, cod, userId, modifiedTime);
                AddModifyLogIfChanged(
                    modifyLogs, request.Id, "手續費", oldFee, fee, userId, modifiedTime);
                if (modifyLogs.Any())
                {
                    JetfDb.FeeMasterDetailModifyLogs.AddRange(modifyLogs);
                }

                JetfDb.SaveChanges();
                transaction.Commit();

                return new ReceivableEditResult
                {
                    Id = request.Id,
                    ModifiedTime = modifiedTime
                };
            }
        }

        /// <summary>
        /// 匯出符合條件的全部應收未收明細。
        /// </summary>
        /// <param name="request">查詢條件。</param>
        /// <returns>Excel 檔案內容。</returns>
        public byte[] ExportExcel(ReceivableQueryRequest request)
        {
            var rows = ProjectRows(BuildQuery(request)
                    .OrderByDescending(x => x.FeeMaster.OutDateTime)
                    .ThenByDescending(x => x.Id))
                .ToList();
            var data = BuildListItems(rows);

            // 先取得本次匯出客戶所屬的群組，後續依群組或個別客戶建立頁籤。
            var customerGroupNames = GetCustomerGroupNames(
                data.Select(x => x.CustomerCode));
            var workbook = CreateExcelWorkbook(data, customerGroupNames);

            using (var stream = new MemoryStream())
            {
                workbook.Write(stream);
                return stream.ToArray();
            }
        }

        /// <summary>
        /// 取得海運、空運客戶及客戶群組選項。
        /// </summary>
        /// <returns>客戶選擇彈窗資料。</returns>
        public ReconciliationCustomerSelectionOptions GetCustomerSelectionOptions()
        {
            return _customerSelectionService.GetOptions();
        }

        /// <summary>
        /// 建立應收未收明細的資料庫查詢。
        /// </summary>
        /// <param name="request">查詢條件。</param>
        /// <returns>尚未執行的費用明細查詢。</returns>
        private IQueryable<FeeMasterDetailEntity> BuildQuery(ReceivableQueryRequest request)
        {
            var startDate = ParseDate(request?.OutDateStart, "開始日期");
            var endDate = ParseDate(request?.OutDateEnd, "結束日期");
            if (!startDate.HasValue || !endDate.HasValue)
            {
                throw new ArgumentException("日期為必填，請選擇開始日期與結束日期。");
            }

            if (startDate.HasValue && endDate.HasValue && startDate.Value > endDate.Value)
            {
                throw new ArgumentException("開始日期不可晚於結束日期。");
            }

            var endDateExclusive = endDate?.AddDays(1);
            var customerCodes = (request?.CustomerCodes ?? new List<string>())
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            var trackingNo = request?.TrackingNo?.Trim();
            var dlvInv = request?.DlvInv?.Trim();

            ValidateEnum(request?.Status, "狀態");
            ValidateEnum(request?.CollectionType, "區分");

            var query = JetfDb.FeeMasterDetails
                .AsNoTracking()
                .Where(x => x.FeeMaster.Download == "1")
                .WhereIf(startDate.HasValue,
                    x => x.FeeMaster.OutDateTime.HasValue && x.FeeMaster.OutDateTime >= startDate.Value)
                .WhereIf(endDateExclusive.HasValue,
                    x => x.FeeMaster.OutDateTime.HasValue && x.FeeMaster.OutDateTime < endDateExclusive.Value)
                .WhereIf(customerCodes.Any(), x => customerCodes.Contains(x.FeeMaster.Customer))
                // 有輸入單號時才套用精確比對，避免空白條件影響查詢結果。
                .WhereIf(!string.IsNullOrWhiteSpace(trackingNo),
                    x => x.TrackingNo == trackingNo)
                .WhereIf(!string.IsNullOrWhiteSpace(dlvInv),
                    x => x.DlvInv == dlvInv)
                .WhereIf(request?.Status == ReceivableStatus.Received,
                    x => x.ReceivedCustomerCodTime.HasValue || x.ReceivedToDlvCodTime.HasValue)
                .WhereIf(request?.Status == ReceivableStatus.Unreceived,
                    x => !x.ReceivedCustomerCodTime.HasValue && !x.ReceivedToDlvCodTime.HasValue)
                .WhereIf(request?.CollectionType == ReceivableCollectionType.Customer,
                    x => (x.CustomerTax ?? 0) > 0)
                .WhereIf(request?.CollectionType == ReceivableCollectionType.Trans,
                    x => !string.IsNullOrEmpty(x.ToDlvCod) &&
                         x.ToDlvCod != "0");

            return query;
        }

        /// <summary>
        /// 將費用明細查詢投影為應收未收資料列。
        /// </summary>
        /// <param name="query">費用明細查詢。</param>
        /// <returns>尚未執行的應收未收資料列查詢。</returns>
        private static IQueryable<ReceivableDataRow> ProjectRows(
            IQueryable<FeeMasterDetailEntity> query)
        {
            return query.Select(x => new ReceivableDataRow
            {
                Id = x.Id,
                OutDateTime = x.FeeMaster.OutDateTime,
                CustomerReconciliationDate = x.ReceivedCustomerCodTime,
                LogisticsReconciliationDate = x.ReconciliationLogisticsId.HasValue
                    ? (DateTime?)x.ReconciliationLogistics.RepaymentDate
                    : null,
                Source = x.FeeMaster.Source,
                Type = x.FeeMaster.Type,
                CustomerCode = x.FeeMaster.Customer,
                DlvCom = x.FeeMaster.DlvCom,
                TrackingNo = x.TrackingNo,
                DlvInv = x.DlvInv,
                TaxNumber = x.TaxNumber,
                Ccfee = x.Ccfee ?? 0,
                Cod = x.Cod ?? 0,
                Fee = x.Fee ?? 0,
                CustomerCod = x.CustomerCod ?? 0,
                CustomerTax = x.CustomerTax ?? 0,
                TransCod = x.TransCod ?? 0,
                ThreePartTax = x.ThreePartTax,
                FourPartTax = x.FourPartTax,
                JetfPayment = x.JetfPayment ?? 0,
                ToDlvCod = x.ToDlvCod,
                ReceivedCustomerCod = x.ReceivedCustomerCod ?? 0,
                ReceivedToDlvCod = x.ReceivedToDlvCod ?? 0,
                UnreceivedReason = x.UnreceivedReason,
                TaxPayer = x.TaxPayer
            });
        }

        /// <summary>
        /// 將資料庫投影資料轉換為畫面及匯出使用的明細。
        /// </summary>
        /// <param name="rows">資料庫投影資料。</param>
        /// <returns>包含客戶名稱及計算金額的應收未收明細。</returns>
        private List<ReceivableListItem> BuildListItems(List<ReceivableDataRow> rows)
        {
            var customerCodes = rows
                .Select(x => x.CustomerCode)
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            var customerNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            AddCustomerNames(customerNames, GetSeaCustomerNames(customerCodes));
            AddCustomerNames(customerNames, GetAirCustomerNames(customerCodes));

            // 空運派件公司主檔資料量小，直接一次載入全部代號與中文名稱供 tact、FTZ 資料使用。
            var airTransNames = GetAllAirTransNames();

            var data = rows.Select(row =>
            {
                var transCod = row.TransCod;
                var codSubtotal = row.CustomerCod + row.ToDlvCod.ToInt();
                var receivedAmount = row.ReceivedCustomerCod + row.ReceivedToDlvCod;
                string customerName;
                customerNames.TryGetValue(row.CustomerCode ?? string.Empty, out customerName);
                var dlvCom = row.DlvCom;

                if (IsAirSource(row.Source))
                {
                    string transName;
                    if (airTransNames.TryGetValue(row.DlvCom ?? string.Empty, out transName) &&
                        !string.IsNullOrWhiteSpace(transName))
                    {
                        dlvCom = transName;
                    }
                }

                return new ReceivableListItem
                {
                    Id = row.Id,
                    PostingDate = row.OutDateTime?.ToString("yyyy/MM/dd"),
                    CustomerReconciliationDate = row.CustomerReconciliationDate?.ToString("yyyy/MM/dd"),
                    LogisticsReconciliationDate = row.LogisticsReconciliationDate?.ToString("yyyy/MM/dd"),
                    Source = row.Source,
                    Type = row.Type,
                    CustomerCode = row.CustomerCode,
                    CustomerName = string.IsNullOrWhiteSpace(customerName)
                        ? row.CustomerCode
                        : customerName,
                    DlvCom = dlvCom,
                    OutDateTime = row.OutDateTime?.ToString("yyyy/MM/dd HH:mm:ss"),
                    TrackingNo = row.TrackingNo,
                    DlvInv = row.DlvInv,
                    TaxNumber = row.TaxNumber,
                    CodSubtotal = codSubtotal,
                    ReceivedAmount = receivedAmount,
                    UnreceivedAmount = codSubtotal - receivedAmount,
                    CustomerTax = row.CustomerTax,
                    TransCod = transCod,
                    ThreePartTax = row.ThreePartTax,
                    FourPartTax = row.FourPartTax,
                    JetfPayment = row.JetfPayment,
                    Ccfee = row.Ccfee,
                    RedispatchFreight = string.Empty,
                    Cod = row.Cod,
                    Fee = row.Fee,
                    UnreceivedReason = row.UnreceivedReason,
                    OriginalTaxPayer = IsAirSource(row.Source) ? null : row.TaxPayer
                };
            }).ToList();

            PopulateAirOriginalTaxPayers(data);
            return data;
        }

        /// <summary>
        /// 判斷費用資料是否為空運來源。
        /// </summary>
        /// <param name="source">費用主檔來源。</param>
        /// <returns>是否使用原始貨件清單的收件人。</returns>
        private static bool IsAirSource(string source)
        {
            return string.Equals(source, "FTZ", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(source, "tact", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// 依單號批次取得空運原始貨件清單的收件人。
        /// </summary>
        /// <param name="data">查詢或匯出的明細。</param>
        private void PopulateAirOriginalTaxPayers(List<ReceivableListItem> data)
        {
            var trackingNumbers = data
                .Where(item => IsAirSource(item.Source) && !string.IsNullOrWhiteSpace(item.TrackingNo))
                .Select(item => item.TrackingNo)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (!trackingNumbers.Any())
            {
                return;
            }

            var recipients = DataCenterDb.OriginalLists
                .AsNoTracking()
                .WhereBulkContains(
                    DataCenterDb,
                    trackingNumbers,
                    original => original.TrackingNo,
                    trackingNo => trackingNo,
                    original => new { original.Id, original.TrackingNo, original.Recipient })
                .Where(original => !string.IsNullOrWhiteSpace(original.TrackingNo))
                .GroupBy(original => original.TrackingNo, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(
                    group => group.Key,
                    group => group.OrderByDescending(original => original.Id).First().Recipient,
                    StringComparer.OrdinalIgnoreCase);

            foreach (var item in data.Where(item => IsAirSource(item.Source)))
            {
                if (!string.IsNullOrWhiteSpace(item.TrackingNo) &&
                    recipients.TryGetValue(item.TrackingNo, out var recipient))
                {
                    item.OriginalTaxPayer = recipient;
                }
            }
        }

        /// <summary>
        /// 驗證並取得修改請求中的金額。
        /// </summary>
        /// <param name="value">待驗證金額。</param>
        /// <param name="fieldName">欄位名稱。</param>
        /// <returns>驗證後的金額。</returns>
        private static int GetAmount(int? value, string fieldName)
        {
            if (!value.HasValue)
            {
                throw new ArgumentException($"{fieldName}金額格式不正確。");
            }

            if (value.Value < 0)
            {
                throw new ArgumentException($"{fieldName}金額不可小於 0。");
            }

            return value.Value;
        }

        /// <summary>
        /// 建立單一金額欄位的修改紀錄。
        /// </summary>
        /// <param name="detailId">費用主檔明細識別碼。</param>
        /// <param name="fieldName">金額欄位名稱。</param>
        /// <param name="oldValue">修改前金額。</param>
        /// <param name="newValue">修改後金額。</param>
        /// <param name="userId">修改人員。</param>
        /// <param name="modifiedTime">修改時間。</param>
        /// <returns>修改紀錄。</returns>
        private static FeeMasterDetailModifyLogEntity CreateModifyLog(
            int detailId,
            string fieldName,
            int oldValue,
            int newValue,
            string userId,
            DateTime modifiedTime)
        {
            return new FeeMasterDetailModifyLogEntity
            {
                FeeMasterDetailId = detailId,
                FieldName = fieldName,
                OldValue = oldValue,
                NewValue = newValue,
                ModifiedUserId = userId,
                ModifiedTime = modifiedTime
            };
        }

        /// <summary>
        /// 只有金額異動時才加入修改紀錄。
        /// </summary>
        /// <param name="modifyLogs">修改紀錄集合。</param>
        /// <param name="detailId">費用主檔明細識別碼。</param>
        /// <param name="fieldName">金額欄位名稱。</param>
        /// <param name="oldValue">修改前金額。</param>
        /// <param name="newValue">修改後金額。</param>
        /// <param name="userId">修改人員。</param>
        /// <param name="modifiedTime">修改時間。</param>
        private static void AddModifyLogIfChanged(
            ICollection<FeeMasterDetailModifyLogEntity> modifyLogs,
            int detailId,
            string fieldName,
            int oldValue,
            int newValue,
            string userId,
            DateTime modifiedTime)
        {
            if (oldValue != newValue)
            {
                modifyLogs.Add(CreateModifyLog(
                    detailId, fieldName, oldValue, newValue, userId, modifiedTime));
            }
        }

        /// <summary>
        /// 取得客戶代號所屬的客戶群組名稱。
        /// </summary>
        /// <param name="customerCodes">匯出資料包含的客戶代號。</param>
        /// <returns>以客戶代號為鍵、群組名稱為值的對照表。</returns>
        private Dictionary<string, string> GetCustomerGroupNames(IEnumerable<string> customerCodes)
        {
            var codes = customerCodes
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (!codes.Any())
            {
                return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            }

            return JetfDb.ReconciliationCustomerGroupDetails
                .AsNoTracking()
                // 僅查詢本次匯出資料包含的客戶，避免載入不需要的群組明細。
                .Where(x => codes.Contains(x.CustCode))
                // 透過 Navigation Property 取得群組名稱，不需手動撰寫 join。
                .Select(x => new
                {
                    x.CustCode,
                    x.CustomerGroup.GroupName
                })
                .ToList()
                .Where(x => !string.IsNullOrWhiteSpace(x.CustCode) &&
                            !string.IsNullOrWhiteSpace(x.GroupName))
                .GroupBy(x => x.CustCode.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(
                    group => group.Key,
                    group => group.First().GroupName.Trim(),
                    StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// 將客戶名稱加入目標字典，已存在的客戶代號不覆蓋。
        /// </summary>
        /// <param name="target">合併後的客戶名稱字典。</param>
        /// <param name="source">要加入的客戶名稱字典。</param>
        private static void AddCustomerNames(
            IDictionary<string, string> target,
            IDictionary<string, string> source)
        {
            foreach (var item in source)
            {
                if (!target.ContainsKey(item.Key) && !string.IsNullOrWhiteSpace(item.Value))
                {
                    target.Add(item.Key, item.Value);
                }
            }
        }

        /// <summary>
        /// 解析 yyyy-MM-dd 格式的日期字串。
        /// </summary>
        /// <param name="value">日期字串。</param>
        /// <param name="fieldName">錯誤訊息使用的欄位名稱。</param>
        /// <returns>解析後的日期；空白字串回傳 null。</returns>
        private static DateTime? ParseDate(string value, string fieldName)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            DateTime result;
            if (!DateTime.TryParseExact(
                value.Trim(),
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out result))
            {
                throw new ArgumentException($"{fieldName}格式錯誤，請使用 yyyy-MM-dd。");
            }

            return result.Date;
        }

        /// <summary>
        /// 驗證可空列舉值是否為已定義的選項。
        /// </summary>
        /// <typeparam name="TEnum">列舉類型。</typeparam>
        /// <param name="value">要驗證的列舉值。</param>
        /// <param name="fieldName">錯誤訊息使用的欄位名稱。</param>
        private static void ValidateEnum<TEnum>(TEnum? value, string fieldName)
            where TEnum : struct
        {
            if (value.HasValue && !Enum.IsDefined(typeof(TEnum), value.Value))
            {
                throw new ArgumentException($"{fieldName}選項不正確。");
            }
        }

        /// <summary>
        /// 建立應收未收明細 Excel 活頁簿。
        /// </summary>
        /// <param name="data">要匯出的應收未收明細。</param>
        /// <param name="customerGroupNames">客戶代號與群組名稱對照表。</param>
        /// <returns>完成欄位、資料及格式設定的 Excel 活頁簿。</returns>
        private static IWorkbook CreateExcelWorkbook(
            List<ReceivableListItem> data,
            IDictionary<string, string> customerGroupNames)
        {
            IWorkbook workbook = new XSSFWorkbook();
            var headerStyle = NpoiStyle.CreateHeaderStyle(workbook);
            var dataStyle = NpoiStyle.CreateDataStyle(workbook);
            var numberStyle = NpoiStyle.CreateNumberStyle(workbook);
            var headers = new[]
            {
                "序號", "掛帳日", "客戶銷帳日", "物流銷帳日", "資料來源", "報關類別", "客戶", "派件公司", "出倉時間",
                "分提單號", "物流貨號", "稅單號碼", "代收小計", "已收金額", "未收金額",
                "跟廠商收", "跟派件收", "三聯稅單", "四聯稅單", "捷豐支付", "報關費", "重派運費", "到付款",
                "手續費", "未回收原因", "原單納稅義務人"
            };

            CreateSummarySheet(workbook, data, headerStyle, dataStyle, numberStyle);
            CreateExcelSheet(
                workbook,
                "全部明細",
                data,
                headers,
                headerStyle,
                dataStyle,
                numberStyle);

            var usedSheetNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var sheetGroups = data
                .GroupBy(item =>
                {
                    string groupName;

                    // 已加入群組的客戶共用群組鍵；未加入群組的客戶仍以代號區分，避免同名客戶被合併。
                    return customerGroupNames.TryGetValue(
                        item.CustomerCode ?? string.Empty,
                        out groupName)
                        ? $"GROUP:{groupName}"
                        : $"CUSTOMER:{item.CustomerCode ?? string.Empty}";
                })
                .OrderBy(group => group.Key)
                .ToList();

            foreach (var group in sheetGroups)
            {
                var firstItem = group.First();
                string groupName;

                // 群組資料使用群組名稱作為頁籤名稱，未分組資料使用轉換後的客戶中文名稱。
                var sheetName = customerGroupNames.TryGetValue(
                    firstItem.CustomerCode ?? string.Empty,
                    out groupName)
                    ? groupName
                    : firstItem.CustomerName;

                CreateExcelSheet(
                    workbook,
                    CreateUniqueSheetName(sheetName, usedSheetNames),
                    group.ToList(),
                    headers,
                    headerStyle,
                    dataStyle,
                    numberStyle);
            }

            return workbook;
        }

        /// <summary>
        /// 建立依掛帳日與資料來源彙總的第一個頁籤。
        /// </summary>
        /// <param name="workbook">Excel 活頁簿。</param>
        /// <param name="data">要匯出的全部明細。</param>
        /// <param name="headerStyle">標題儲存格樣式。</param>
        /// <param name="dataStyle">一般資料儲存格樣式。</param>
        /// <param name="numberStyle">金額儲存格樣式。</param>
        private static void CreateSummarySheet(
            IWorkbook workbook,
            IReadOnlyList<ReceivableListItem> data,
            ICellStyle headerStyle,
            ICellStyle dataStyle,
            ICellStyle numberStyle)
        {
            var sheet = workbook.CreateSheet("總表");
            var headers = new[] { "項次", "日期", "資料來源", "跟廠商收", "跟派件收", "稅金合計" };
            NpoiCell.CreateHeaderCells(sheet.CreateRow(0), headers, headerStyle);

            var groups = data
                .GroupBy(item => new { item.PostingDate, item.Source })
                .Select(group => new
                {
                    group.Key.PostingDate,
                    group.Key.Source,
                    CustomerTax = group.Sum(item => (long)item.CustomerTax),
                    TransCod = group.Sum(item => (long)item.TransCod)
                })
                .ToList();
            long totalCustomerTax = 0;
            long totalTransCod = 0;
            for (var index = 0; index < groups.Count; index++)
            {
                var group = groups[index];
                totalCustomerTax += group.CustomerTax;
                totalTransCod += group.TransCod;
                var row = sheet.CreateRow(index + 1);

                NpoiCell.CreateIntCell(row, 0, index + 1, dataStyle);
                NpoiCell.CreateCell(row, 1, group.PostingDate?.Replace("/", string.Empty), dataStyle);
                NpoiCell.CreateCell(row, 2, group.Source, dataStyle);
                NpoiCell.CreateDoubleCell(row, 3, group.CustomerTax, numberStyle);
                NpoiCell.CreateDoubleCell(row, 4, group.TransCod, numberStyle);
                NpoiCell.CreateDoubleCell(row, 5, group.CustomerTax + group.TransCod, numberStyle);
            }

            var totalRow = sheet.CreateRow(groups.Count + 1);
            NpoiCell.CreateCell(totalRow, 0, "合計", headerStyle);
            NpoiCell.CreateDoubleCell(totalRow, 3, totalCustomerTax, numberStyle);
            NpoiCell.CreateDoubleCell(totalRow, 4, totalTransCod, numberStyle);
            NpoiCell.CreateDoubleCell(totalRow, 5, totalCustomerTax + totalTransCod, numberStyle);

            sheet.AutoSizeColumns(headers.Length, scale: 1.2, minWidth: 12);
        }

        /// <summary>
        /// 建立單一客戶或客戶群組的 Excel 頁籤。
        /// </summary>
        /// <param name="workbook">Excel 活頁簿。</param>
        /// <param name="sheetName">頁籤名稱。</param>
        /// <param name="data">頁籤內的應收未收明細。</param>
        /// <param name="headers">欄位標題。</param>
        /// <param name="headerStyle">標題儲存格樣式。</param>
        /// <param name="dataStyle">一般資料儲存格樣式。</param>
        /// <param name="numberStyle">金額儲存格樣式。</param>
        private static void CreateExcelSheet(
            IWorkbook workbook,
            string sheetName,
            IReadOnlyList<ReceivableListItem> data,
            string[] headers,
            ICellStyle headerStyle,
            ICellStyle dataStyle,
            ICellStyle numberStyle)
        {
            var sheet = workbook.CreateSheet(sheetName);
            NpoiCell.CreateHeaderCells(sheet.CreateRow(0), headers, headerStyle);
            for (var index = 0; index < data.Count; index++)
            {
                var item = data[index];
                var row = sheet.CreateRow(index + 1);
                var column = 0;

                NpoiCell.CreateIntCell(row, column++, index + 1, dataStyle);
                NpoiCell.CreateCell(row, column++, item.PostingDate, dataStyle);
                NpoiCell.CreateCell(row, column++, item.CustomerReconciliationDate, dataStyle);
                NpoiCell.CreateCell(row, column++, item.LogisticsReconciliationDate, dataStyle);
                NpoiCell.CreateCell(row, column++, item.Source, dataStyle);
                NpoiCell.CreateCell(row, column++, item.Type, dataStyle);
                NpoiCell.CreateCell(row, column++, item.CustomerName, dataStyle);
                NpoiCell.CreateCell(row, column++, item.DlvCom, dataStyle);
                NpoiCell.CreateCell(row, column++, item.OutDateTime, dataStyle);
                NpoiCell.CreateCell(row, column++, item.TrackingNo, dataStyle);
                NpoiCell.CreateCell(row, column++, item.DlvInv, dataStyle);
                NpoiCell.CreateCell(row, column++, item.TaxNumber, dataStyle);
                NpoiCell.CreateIntCell(row, column++, item.CodSubtotal, numberStyle);
                NpoiCell.CreateIntCell(row, column++, item.ReceivedAmount, numberStyle);
                NpoiCell.CreateIntCell(row, column++, item.UnreceivedAmount, numberStyle);
                NpoiCell.CreateIntCell(row, column++, item.CustomerTax, numberStyle);
                NpoiCell.CreateIntCell(row, column++, item.TransCod, numberStyle);
                NpoiCell.CreateIntCell(row, column++, item.ThreePartTax, numberStyle);
                NpoiCell.CreateIntCell(row, column++, item.FourPartTax, numberStyle);
                NpoiCell.CreateIntCell(row, column++, item.JetfPayment, numberStyle);
                NpoiCell.CreateIntCell(row, column++, item.Ccfee, numberStyle);
                NpoiCell.CreateCell(row, column++, item.RedispatchFreight, dataStyle);
                NpoiCell.CreateIntCell(row, column++, item.Cod, numberStyle);
                NpoiCell.CreateIntCell(row, column++, item.Fee, numberStyle);
                NpoiCell.CreateCell(row, column++, item.UnreceivedReason, dataStyle);
                NpoiCell.CreateCell(row, column, item.OriginalTaxPayer, dataStyle);
            }

            sheet.AutoSizeColumns(headers.Length, scale: 1.2, minWidth: 12);
        }

        /// <summary>
        /// 產生符合 Excel 限制且不重複的頁籤名稱。
        /// </summary>
        /// <param name="value">原始頁籤名稱。</param>
        /// <param name="usedNames">已使用的頁籤名稱。</param>
        /// <returns>可安全建立且不重複的頁籤名稱。</returns>
        private static string CreateUniqueSheetName(string value, ISet<string> usedNames)
        {
            var invalidCharacters = new[] { '\\', '/', '?', '*', '[', ']', ':' };
            var safeName = string.IsNullOrWhiteSpace(value) ? "未指定客戶" : value.Trim();

            // Excel 頁籤不可包含特定符號，且名稱長度不可超過 31 個字元。
            foreach (var character in invalidCharacters)
            {
                safeName = safeName.Replace(character, '_');
            }

            safeName = safeName.Length > 31 ? safeName.Substring(0, 31) : safeName;
            var candidate = safeName;
            var suffix = 1;
            while (!usedNames.Add(candidate))
            {
                var suffixText = $"_{suffix++}";
                candidate = safeName.Substring(
                    0,
                    Math.Min(safeName.Length, 31 - suffixText.Length)) + suffixText;
            }

            return candidate;
        }
    }
}
