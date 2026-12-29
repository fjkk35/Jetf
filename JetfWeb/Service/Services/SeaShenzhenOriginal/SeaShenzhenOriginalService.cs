using NLog;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using Service.Data;
using Service.EnumTax;
using Service.Extensions;
using Service.Models;
using Service.Services.SeaShenzhenOriginal.Domain;
using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Service.Services.SeaShenzhenOriginal
{
    /// <summary>
    /// 新遞託運資料上傳、查詢與範例下載服務。
    /// </summary>
    public class SeaShenzhenOriginalService : _BaseService
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly ICurrentUser _currentUser;
        private const string HctTransName = "新竹";

        private static readonly string[] RequiredHeaders =
        {
            "報關號碼",
            "提單號碼",
            "訂單編號",
            "託運單號(條碼號)",
            "廠商交易時間",
            "寄件通路",
            "*收件人姓名",
            "收件門市代碼/地址(含配送備註)",
            "*收件人手機/電話",
            "商品名稱",
            "*代收金額",
            "數量",
            "材積",
            "重量",
            "備註",
            "認領人",
            "稅金支付方式",
            "主提單號碼",
            "報關行"
        };

        /// <summary>
        /// 上傳報關行文字對應的報關行，接受 enum 的 Description 與 Alias 名稱。
        /// </summary>
        private static readonly Dictionary<string, SeaShenzhenTaxDataType> DataTypeNameMap = Enum.GetValues(typeof(SeaShenzhenTaxDataType))
            .Cast<SeaShenzhenTaxDataType>()
            .SelectMany(x => new[] { x.ToDescription() }
                .Concat(x.GetAliases())
                .Select(name => new KeyValuePair<string, SeaShenzhenTaxDataType>(name, x)))
            .ToDictionary(x => x.Key, x => x.Value);

        /// <summary>
        /// 傳送給 HCT 的欄位對應中文說明，對應 SeaShenzhenHctClient 的送出欄位。
        /// </summary>
        private static readonly Dictionary<string, string> HctRequestFieldLabels = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "epino", "報關號碼" },
            { "ercsig", "收件人姓名" },
            { "ertel1", "收件人電話" },
            { "eraddr", "收件地址" },
            { "ejamt", "件數" },
            { "eqamt", "重量" },
            { "escsno", "客戶代號" },
            { "edelno", "託運單號" },
            { "eqmny", "代收金額" }
        };

        public SeaShenzhenOriginalService(JetfDbContext jetfDbContext, DataCenterDbContext dataCenterDbContext, ICurrentUser currentUser)
            : base(jetfDbContext, dataCenterDbContext)
        {
            _currentUser = currentUser;
        }

        /// <summary>
        /// 依條件查詢新遞託運資料。
        /// </summary>
        public SeaShenzhenOriginalQueryResponse GetData(SeaShenzhenOriginalQueryRequest request)
        {
            request = request ?? new SeaShenzhenOriginalQueryRequest();

            var pageIndex = request.PageIndex > 0 ? request.PageIndex : 1;
            var pageSize = request.PageSize > 0 ? request.PageSize : 10;
            pageSize = Math.Min(pageSize, 200);

            var startDate = ParseDateOnly(request.DataDateStart);
            var endDate = ParseDateOnly(request.DataDateEnd);
            var trackingNo = NullIfEmpty(request.TrackingNo);
            var blNo = NullIfEmpty(request.BlNo);
            var orderNo = NullIfEmpty(request.OrderNo);
            var jetfSerial = NullIfEmpty(request.JetfSerial);
            var importer = NullIfEmpty(request.Importer);
            var importerPhone = NullIfEmpty(request.ImporterPhone);
            var taxPayment = NullIfEmpty(request.TaxPayment);
            var dataType = NullIfEmpty(request.DataType);
            var hctSendStatus = NullIfEmpty(request.HctSendStatus);
            var shipDateStart = ParseDateOnly(request.ShipDateStart);
            var shipDateEnd = ParseDateOnly(request.ShipDateEnd);

            var query =
                from original in JetfDb.SeaShenzhenOriginals.AsNoTracking()
                join feeMaster in JetfDb.ShenzhenFeeMasters.AsNoTracking()
                    on original.JetfSerial equals feeMaster.DlvInv into feeMasterGroup
                from feeMaster in feeMasterGroup.DefaultIfEmpty()
                join clearance in JetfDb.SeaShenzhenClearanceDates.AsNoTracking()
                    on original.MainNumber equals clearance.MainNumber into clearanceGroup
                from clearance in clearanceGroup.DefaultIfEmpty()
                select new
                {
                    Original = original,
                    FeeMaster = feeMaster,
                    ClearanceDate = clearance.ClearanceDate,
                    HctDelivery = original.HctDelivery
                };

            if (startDate.HasValue)
            {
                query = query.Where(x => x.Original.DataDate >= startDate.Value);
            }

            if (endDate.HasValue)
            {
                var endDateExclusive = endDate.Value.AddDays(1);
                query = query.Where(x => x.Original.DataDate < endDateExclusive);
            }

            if (!string.IsNullOrWhiteSpace(trackingNo))
            {
                query = query.Where(x => x.Original.TrackingNo.Contains(trackingNo));
            }

            if (!string.IsNullOrWhiteSpace(blNo))
            {
                query = query.Where(x => x.Original.BlNo.Contains(blNo));
            }

            if (!string.IsNullOrWhiteSpace(orderNo))
            {
                query = query.Where(x => x.Original.OrderNo.Contains(orderNo));
            }

            if (!string.IsNullOrWhiteSpace(jetfSerial))
            {
                query = query.Where(x => x.Original.JetfSerial.Contains(jetfSerial));
            }

            if (!string.IsNullOrWhiteSpace(importer))
            {
                query = query.Where(x => x.Original.Importer.Contains(importer));
            }

            if (!string.IsNullOrWhiteSpace(importerPhone))
            {
                query = query.Where(x => x.Original.ImporterPhone.Contains(importerPhone));
            }

            if (!string.IsNullOrWhiteSpace(taxPayment))
            {
                query = query.Where(x => x.Original.TaxPayment == taxPayment);
            }

            if (!string.IsNullOrWhiteSpace(dataType))
            {
                SeaShenzhenTaxDataType dataTypeValue;
                if (!EnumerableExtensions.TryParseCode<SeaShenzhenTaxDataType>(dataType, out dataTypeValue))
                {
                    throw new Exception("報關行格式錯誤");
                }

                query = query.Where(x => x.Original.DataType == dataTypeValue);
            }

            if (!string.IsNullOrWhiteSpace(hctSendStatus))
            {
                SeaShenzhenHctSendStatus hctSendStatusValue;
                if (!EnumerableExtensions.TryParseCode(hctSendStatus, out hctSendStatusValue))
                {
                    throw new Exception("傳送新竹物流格式錯誤");
                }

                // 判斷方式需與 GetHctSendStatus 一致；僅新竹物流資料需要傳送。
                switch (hctSendStatusValue)
                {
                    case SeaShenzhenHctSendStatus.Success:
                        query = query.Where(x => x.Original.IsHct && x.Original.IsHctSuccess);
                        break;
                    case SeaShenzhenHctSendStatus.Failed:
                        query = query.Where(x => x.Original.IsHct && !x.Original.IsHctSuccess && x.Original.HctSendCount > 0);
                        break;
                    case SeaShenzhenHctSendStatus.NotSent:
                        query = query.Where(x => x.Original.IsHct && !x.Original.IsHctSuccess && x.Original.HctSendCount == 0);
                        break;
                }
            }

            if (request.IsHctClosed.HasValue)
            {
                // 非新竹物流配送的資料沒有貨況，不列入已結案或未結案。
                var isHctClosed = request.IsHctClosed.Value;
                query = query.Where(x => x.Original.IsHct && x.Original.IsHctClosed == isHctClosed);
            }

            if (request.NoShipDate)
            {
                // 不可用 HctDelivery == null，EF 會簡化成 JetfSerial IS NULL，漏掉有單號但尚無貨況的資料。
                query = query.Where(x => !JetfDb.SeaShenzhenHctDeliveries.Any(d => d.JetfSerial == x.Original.JetfSerial));
            }
            else
            {
                if (shipDateStart.HasValue)
                {
                    query = query.Where(x => x.HctDelivery.ShipDate >= shipDateStart.Value);
                }

                if (shipDateEnd.HasValue)
                {
                    var shipDateEndExclusive = shipDateEnd.Value.AddDays(1);
                    query = query.Where(x => x.HctDelivery.ShipDate < shipDateEndExclusive);
                }
            }

            var totalCount = query.Count();
            var data = query
                .OrderByDescending(x => x.Original.DataDate)
                .ThenByDescending(x => x.Original.Id)
                .Skip((pageIndex - 1) * pageSize)
                .Take(pageSize)
                .ToList()
                .Select(x => new SeaShenzhenOriginalQueryRow
                {
                    Id = x.Original.Id,
                    DataDateText = x.Original.DataDate.ToString("yyyy-MM-dd"),
                    DataTypeDisplay = x.Original.DataType.ToDescription(),
                    MainNumber = x.Original.MainNumber,
                    ClearanceDateText = x.ClearanceDate?.ToString("yyyy-MM-dd"),
                    TrackingNo = x.Original.TrackingNo,
                    BlNo = x.Original.BlNo,
                    OrderNo = x.Original.OrderNo,
                    JetfSerial = x.Original.JetfSerial,
                    TransTimeText = x.Original.TransTime.HasValue ? x.Original.TransTime.Value.ToString("yyyy-MM-dd HH:mm:ss") : string.Empty,
                    TransName = x.Original.TransName,
                    Importer = x.Original.Importer,
                    ImporterAddress = x.Original.ImporterAddress,
                    ImporterPhone = x.Original.ImporterPhone,
                    ItemName = x.Original.ItemName,
                    CcText = x.FeeMaster != null
                        ? x.FeeMaster.Cod.ToString()
                        : (x.Original.Cc.HasValue ? x.Original.Cc.Value.ToString("0.##") : string.Empty),
                    Tax = x.FeeMaster != null ? (int?)x.FeeMaster.Tax : null,
                    Fee = x.FeeMaster != null ? (int?)x.FeeMaster.Fee : null,
                    QuantityText = x.Original.Quantity.HasValue ? x.Original.Quantity.Value.ToString() : string.Empty,
                    Volume = x.Original.Volume,
                    GwText = x.Original.Gw.ToString("0.##"),
                    DlvGwText = x.Original.DlvGw.ToString("0.###"),
                    HctSendStatusText = GetHctSendStatus(x.Original)?.ToDescription() ?? string.Empty,
                    ShipDateText = x.HctDelivery?.ShipDate.ToString("yyyy-MM-dd HH:mm"),
                    LatestHctStatus = x.HctDelivery?.DeliveryStatus,
                    LatestHctStatusTimeText = x.HctDelivery?.DeliveryDate.ToString("yyyy-MM-dd HH:mm"),
                    Memo = x.Original.Memo,
                    Claimant = x.Original.Claimant,
                    TaxPayment = GetTaxPaymentDescription(x.Original.TaxPayment)
                })
                .ToList();

            FillPalletFees(data);
            FillCargoSignReceiptFlags(data);

            return new SeaShenzhenOriginalQueryResponse
            {
                TotalCount = totalCount,
                Data = data
            };
        }

        /// <summary>
        /// 依當頁託運單號查詢轉棧板配送金額。已轉棧板時，原代收金額、稅金及手續費顯示為零。
        /// </summary>
        /// <param name="data">已完成分頁的託運資料。</param>
        private void FillPalletFees(List<SeaShenzhenOriginalQueryRow> data)
        {
            var serials = data
                .Select(x => x.JetfSerial)
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct()
                .ToList();

            if (!serials.Any())
            {
                return;
            }

            var palletDeliveryMap = JetfDb.SeaShenzhenPalletDeliveries
                .AsNoTracking()
                .Where(x => serials.Contains(x.JetfSerial))
                .Select(x => new { x.JetfSerial, x.HctPalletFee, x.ShenzhenAgreedPalletFee, x.Cod })
                .ToDictionary(x => x.JetfSerial);

            foreach (var item in data)
            {
                if (item.JetfSerial != null && palletDeliveryMap.TryGetValue(item.JetfSerial, out var pallet))
                {
                    item.HctPalletFee = pallet.HctPalletFee;
                    item.ShenzhenAgreedPalletFee = pallet.ShenzhenAgreedPalletFee;
                    item.HctCod = pallet.Cod;
                    item.CcText = "0";
                    item.Tax = 0;
                    item.Fee = 0;
                }
            }
        }

        /// <summary>
        /// 一次查詢目前頁面託運單號是否有簽收單，避免逐筆查詢。
        /// </summary>
        private void FillCargoSignReceiptFlags(List<SeaShenzhenOriginalQueryRow> data)
        {
            var serials = data
                .Select(x => x.JetfSerial)
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (!serials.Any())
            {
                return;
            }

            var receiptSerials = new HashSet<string>(JetfDb.CargoSignReceipts
                .AsNoTracking()
                .Where(x => serials.Contains(x.JetfSerial))
                .Select(x => x.JetfSerial)
                .Distinct()
                .ToList()
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim()), StringComparer.OrdinalIgnoreCase);

            foreach (var item in data)
            {
                item.HasJetfSerialSignReceipt =
                    !string.IsNullOrWhiteSpace(item.JetfSerial) &&
                    receiptSerials.Contains(item.JetfSerial.Trim());
            }
        }

        /// <summary>
        /// 取得指定託運資料傳送新竹物流的紀錄，最新的在前。
        /// 成功狀態僅代表新竹物流的回應，與本機的代收金額調整結果分開記錄。
        /// </summary>
        /// <param name="seaShenzhenOriginalId">託運原檔主鍵。</param>
        public List<SeaShenzhenHctSendLogRow> GetHctSendLogs(int seaShenzhenOriginalId)
        {
            return JetfDb.SeaShenzhenHctSendLogs
                .AsNoTracking()
                .Where(x => x.SeaShenzhenOriginalId == seaShenzhenOriginalId)
                .OrderByDescending(x => x.CreatedTime)
                .ThenByDescending(x => x.Id)
                .ToList()
                .Select(x => new SeaShenzhenHctSendLogRow
                {
                    Id = x.Id,
                    CreatedTimeText = x.CreatedTime.ToString("yyyy-MM-dd HH:mm:ss"),
                    Success = x.Success,
                    IsSuccess = SeaShenzhenHctClient.IsSuccess(x.Success),
                    ErrMsg = x.ErrMsg,
                    RequestFields = ParseHctRequestFields(x.RequestJson),
                    RequestJson = FormatJson(x.RequestJson),
                    ResponseJson = FormatJson(x.ResponseJson)
                })
                .ToList();
        }

        /// <summary>
        /// 取得傳送新竹物流狀態；非新竹物流資料回傳 null。判斷方式需與 GetData 的篩選條件一致。
        /// </summary>
        private static SeaShenzhenHctSendStatus? GetHctSendStatus(SeaShenzhenOriginalEntity original)
        {
            if (!original.IsHct)
            {
                return null;
            }

            if (original.IsHctSuccess)
            {
                return SeaShenzhenHctSendStatus.Success;
            }

            return original.HctSendCount > 0
                ? SeaShenzhenHctSendStatus.Failed
                : SeaShenzhenHctSendStatus.NotSent;
        }

        /// <summary>
        /// 將傳送給 HCT 的 JSON 轉成含中文說明的欄位清單；無法解析時回傳空清單。
        /// </summary>
        private static List<SeaShenzhenHctSendLogField> ParseHctRequestFields(string requestJson)
        {
            var fields = new List<SeaShenzhenHctSendLogField>();
            if (string.IsNullOrWhiteSpace(requestJson))
            {
                return fields;
            }

            try
            {
                var token = JToken.Parse(requestJson);
                var item = token is JArray array ? array.FirstOrDefault() as JObject : token as JObject;
                if (item == null)
                {
                    return fields;
                }

                foreach (var property in item.Properties())
                {
                    string label;
                    fields.Add(new SeaShenzhenHctSendLogField
                    {
                        Name = property.Name,
                        Label = HctRequestFieldLabels.TryGetValue(property.Name, out label) ? label : property.Name,
                        Value = property.Value.Type == JTokenType.Null ? string.Empty : property.Value.ToString()
                    });
                }
            }
            catch (JsonException)
            {
                fields.Clear();
            }

            return fields;
        }

        /// <summary>
        /// 將 JSON 格式化以便閱讀；非 JSON 內容原樣回傳。
        /// </summary>
        private static string FormatJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return json;
            }

            try
            {
                return JToken.Parse(json).ToString(Formatting.Indented);
            }
            catch (JsonException)
            {
                return json;
            }
        }

        /// <summary>
        /// 上傳新遞託運資料。
        /// </summary>
        public ResponseModel Upload(string filePath, DateTime dataDate)
        {
            try
            {
                var uploadRows = ReadExcelFile(filePath);
                if (!uploadRows.Any())
                {
                    return new ResponseModel("Excel 檔案中沒有資料");
                }

                ValidateUploadRows(uploadRows);

                var failList = uploadRows.Where(x => x.UploadStatus == "失敗").ToList();
                if (failList.Any())
                {
                    var failMessage = $"上傳失敗，共 {failList.Count} 筆資料有錯誤，請修正後重新上傳";
                    return new ResponseModel
                    {
                        status = Status.error,
                        msg = failMessage,
                        ReturnObject = new
                        {
                            count = 0,
                            failCount = failList.Count,
                            data = failList,
                            message = failMessage
                        }
                    };
                }

                var saveResult = SaveUploadRows(uploadRows, dataDate);
                var deleteCodMessage = saveResult.DeleteCodCount > 0
                    ? $"，刪除未銷帳到付款 {saveResult.DeleteCodCount} 筆"
                    : string.Empty;
                var successMessage = $"成功上傳 {uploadRows.Count} 筆資料，新增 {saveResult.InsertCount} 筆，修改 {saveResult.UpdateCount} 筆{deleteCodMessage}";
                return new ResponseModel
                {
                    status = Status.success,
                    msg = successMessage,
                    ReturnObject = new
                    {
                        count = uploadRows.Count,
                        insertCount = saveResult.InsertCount,
                        updateCount = saveResult.UpdateCount,
                        failCount = 0,
                        data = new List<SeaShenzhenOriginalUploadRow>(),
                        message = successMessage
                    }
                };
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "上傳新遞託運資料時發生錯誤");
                return new ResponseModel($"上傳失敗：{ex.Message}");
            }
        }

        /// <summary>
        /// 產生上傳託運資料的 Excel 範例檔。
        /// </summary>
        public byte[] ExportTemplate()
        {
            var workbook = new XSSFWorkbook();
            var sheet = workbook.CreateSheet("上傳託運資料範例");
            var headerStyle = NpoiStyle.CreateHeaderStyle(workbook);
            var dataStyle = NpoiStyle.CreateDataStyle(workbook);

            var headerRow = sheet.CreateRow(0);
            NpoiCell.CreateHeaderCells(headerRow, RequiredHeaders, headerStyle);

            // 欄位順序需與 RequiredHeaders 一致。
            var dataRow = sheet.CreateRow(1);
            var column = 0;
            NpoiCell.CreateCell(dataRow, column++, "T1234567890", dataStyle);
            NpoiCell.CreateCell(dataRow, column++, "BL123456", dataStyle);
            NpoiCell.CreateCell(dataRow, column++, "ORD0001", dataStyle);
            NpoiCell.CreateCell(dataRow, column++, "SF123456789", dataStyle);
            NpoiCell.CreateCell(dataRow, column++, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), dataStyle);
            NpoiCell.CreateCell(dataRow, column++, HctTransName, dataStyle);
            NpoiCell.CreateCell(dataRow, column++, "王小明", dataStyle);
            NpoiCell.CreateCell(dataRow, column++, "台北市中正區測試路1號", dataStyle);
            NpoiCell.CreateCell(dataRow, column++, "0912345678", dataStyle);
            NpoiCell.CreateCell(dataRow, column++, "測試商品", dataStyle);
            NpoiCell.CreateDoubleCell(dataRow, column++, 100, dataStyle);
            NpoiCell.CreateIntCell(dataRow, column++, 1, dataStyle);
            NpoiCell.CreateDoubleCell(dataRow, column++, 1.25, dataStyle);
            NpoiCell.CreateDoubleCell(dataRow, column++, 1.5, dataStyle);
            NpoiCell.CreateCell(dataRow, column++, "備註", dataStyle);
            NpoiCell.CreateCell(dataRow, column++, "認領人", dataStyle);
            NpoiCell.CreateCell(dataRow, column++, ShenzhenTaxPayment.XD.ToString(), dataStyle);
            NpoiCell.CreateCell(dataRow, column++, "MBL123456", dataStyle);
            NpoiCell.CreateCell(dataRow, column, SeaShenzhenTaxDataType.Jetf.ToDescription(), dataStyle);

            for (var index = 0; index < RequiredHeaders.Length; index++)
            {
                sheet.AutoSizeColumn(index);
                if (sheet.GetColumnWidth(index) < 3000)
                {
                    sheet.SetColumnWidth(index, 3000);
                }
            }

            using (var stream = new MemoryStream())
            {
                workbook.Write(stream);
                return stream.ToArray();
            }
        }

        /// <summary>
        /// 讀取上傳 Excel 內容並轉成系統使用的列資料。
        /// </summary>
        private List<SeaShenzhenOriginalUploadRow> ReadExcelFile(string filePath)
        {
            var result = new List<SeaShenzhenOriginalUploadRow>();

            using (var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read))
            {
                IWorkbook workbook = new XSSFWorkbook(stream);
                var sheet = workbook.GetSheetAt(0);
                if (sheet == null)
                {
                    return result;
                }

                int headerRowIndex;
                var headerMap = GetHeaderMap(sheet, out headerRowIndex);

                for (var i = headerRowIndex + 1; i <= sheet.LastRowNum; i++)
                {
                    var row = sheet.GetRow(i);
                    if (row == null)
                    {
                        continue;
                    }

                    var volumeText = GetCellValue(row, headerMap, "材積");
                    var model = new SeaShenzhenOriginalUploadRow
                    {
                        RowNo = i + 1,
                        TrackingNo = GetCellValue(row, headerMap, "報關號碼"),
                        MainNumber = GetCellValue(row, headerMap, "主提單號碼"),
                        BlNo = GetCellValue(row, headerMap, "提單號碼"),
                        OrderNo = GetCellValue(row, headerMap, "訂單編號"),
                        JetfSerial = GetCellValue(row, headerMap, "託運單號(條碼號)"),
                        TransTimeText = GetCellValue(row, headerMap, "廠商交易時間"),
                        TransName = GetCellValue(row, headerMap, "寄件通路"),
                        Importer = GetCellValue(row, headerMap, "*收件人姓名"),
                        ImporterAddress = GetCellValue(row, headerMap, "收件門市代碼/地址(含配送備註)"),
                        ImporterPhone = GetCellValue(row, headerMap, "*收件人手機/電話"),
                        ItemName = GetCellValue(row, headerMap, "商品名稱"),
                        CcText = GetCellValue(row, headerMap, "*代收金額"),
                        QuantityText = GetCellValue(row, headerMap, "數量"),
                        Volume = KeepTwoDecimals(ParseNullableDecimal(volumeText)),
                        GwText = GetCellValue(row, headerMap, "重量"),
                        Memo = GetCellValue(row, headerMap, "備註"),
                        Claimant = GetCellValue(row, headerMap, "認領人"),
                        TaxPayment = GetCellValue(row, headerMap, "稅金支付方式"),
                        DataTypeText = GetCellValue(row, headerMap, "報關行"),
                        UploadStatus = "成功",
                        FailFieldName = string.Empty,
                        FailReason = string.Empty
                    };

                    if (IsEmptyRow(model, volumeText))
                    {
                        continue;
                    }

                    model.TransTime = ParseNullableDate(row, headerMap["廠商交易時間"], model.TransTimeText);
                    model.Cc = ParseNullableInt(model.CcText);
                    model.Quantity = ParseNullableInt(model.QuantityText);
                    model.Gw = KeepTwoDecimals(ParseNullableDecimal(model.GwText));

                    result.Add(model);
                }
            }

            return result;
        }

        /// <summary>
        /// 依標題列建立欄位名稱與欄位索引的對照表。
        /// </summary>
        private Dictionary<string, int> GetHeaderMap(ISheet sheet, out int headerRowIndex)
        {
            for (var i = 0; i <= sheet.LastRowNum; i++)
            {
                var row = sheet.GetRow(i);
                if (row == null)
                {
                    continue;
                }

                var headerMap = new Dictionary<string, int>();
                for (var c = 0; c < row.LastCellNum; c++)
                {
                    var header = row.GetCellData(c);
                    if (!string.IsNullOrWhiteSpace(header) && !headerMap.ContainsKey(header))
                    {
                        headerMap.Add(header, c);
                    }
                }

                if (RequiredHeaders.All(headerMap.ContainsKey))
                {
                    headerRowIndex = i;
                    return headerMap;
                }
            }

            throw new Exception($"Excel 欄位格式不正確，需包含欄位：{string.Join("、", RequiredHeaders)}");
        }

        /// <summary>
        /// 驗證上傳資料格式與必填欄位，並寫入失敗原因。
        /// </summary>
        private void ValidateUploadRows(List<SeaShenzhenOriginalUploadRow> uploadRows)
        {
            foreach (var item in uploadRows)
            {
                if (string.IsNullOrWhiteSpace(item.JetfSerial))
                {
                    AddValidationError(item, "託運單號(條碼號)", "必填");
                }

                if (string.IsNullOrWhiteSpace(item.Importer))
                {
                    AddValidationError(item, "*收件人姓名", "必填");
                }

                if (string.IsNullOrWhiteSpace(item.ImporterPhone))
                {
                    AddValidationError(item, "*收件人手機/電話", "必填");
                }

                if (string.IsNullOrWhiteSpace(item.CcText))
                {
                    AddValidationError(item, "*代收金額", "必填");
                }

                if (!string.IsNullOrWhiteSpace(item.TransTimeText) && !item.TransTime.HasValue)
                {
                    AddValidationError(item, "廠商交易時間", "格式錯誤");
                }

                if (!string.IsNullOrWhiteSpace(item.CcText) && !item.Cc.HasValue)
                {
                    AddValidationError(item, "*代收金額", "格式錯誤");
                }

                if (!string.IsNullOrWhiteSpace(item.QuantityText) && !item.Quantity.HasValue)
                {
                    AddValidationError(item, "數量", "格式錯誤");
                }

                if (!item.Volume.HasValue)
                {
                    AddValidationError(item, "材積", "必填");
                }

                if (!item.Gw.HasValue)
                {
                    AddValidationError(item, "重量", "必填");
                }

                if (string.IsNullOrWhiteSpace(item.TransName))
                {
                    AddValidationError(item, "寄件通路", "必填");
                }
                else if (!string.Equals(item.TransName.Trim(), HctTransName, StringComparison.Ordinal))
                {
                    AddValidationError(item, "寄件通路", "僅支援新竹");
                }

                if (string.IsNullOrWhiteSpace(item.TaxPayment))
                {
                    AddValidationError(item, "稅金支付方式", "必填");
                }
                else
                {
                    ShenzhenTaxPayment taxPayment;
                    if (!EnumerableExtensions.TryParseCode(item.TaxPayment, out taxPayment))
                    {
                        AddValidationError(item, "稅金支付方式", "僅支援 XD 或 C");
                    }
                    else
                    {
                        item.TaxPayment = taxPayment.ToString();
                    }
                }

                if (string.IsNullOrWhiteSpace(item.DataTypeText))
                {
                    AddValidationError(item, "報關行", "必填");
                }
                else
                {
                    SeaShenzhenTaxDataType dataType;
                    if (DataTypeNameMap.TryGetValue(item.DataTypeText.Trim(), out dataType))
                    {
                        item.DataType = dataType;
                    }
                    else
                    {
                        var supportedNames = string.Join("、", Enum.GetValues(typeof(SeaShenzhenTaxDataType))
                            .Cast<SeaShenzhenTaxDataType>()
                            .Select(x => x.ToDescription()));
                        AddValidationError(item, "報關行", $"僅支援{supportedNames}");
                    }
                }
            }

            var duplicateJetfSerials = uploadRows
                .Where(x => !string.IsNullOrWhiteSpace(x.JetfSerial))
                .GroupBy(x => x.JetfSerial.Trim(), StringComparer.OrdinalIgnoreCase)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var item in uploadRows.Where(x => !string.IsNullOrWhiteSpace(x.JetfSerial) && duplicateJetfSerials.Contains(x.JetfSerial.Trim())))
            {
                AddValidationError(item, "託運單號(條碼號)", "Excel 內資料重複");
            }

            foreach (var item in uploadRows.Where(x => x.UploadStatus != "失敗"))
            {
                item.UploadStatus = "成功";
            }
        }

        /// <summary>
        /// 在同一交易內儲存託運資料、同步主號清關資料及轉入代收款，代收款為 0 時刪除尚未銷帳的到付款資料。
        /// </summary>
        private SaveResult SaveUploadRows(List<SeaShenzhenOriginalUploadRow> uploadRows, DateTime dataDate)
        {
            var now = DateTime.Now;
            var userId = _currentUser.UserId;
            var jetfSerials = uploadRows
                .Select(x => x.JetfSerial.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var insertCount = 0;
            var updateCount = 0;
            var deleteCodCount = 0;

            using (var transaction = JetfDb.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                try
                {
                    var existingMap = JetfDb.SeaShenzhenOriginals
                        .Where(x => jetfSerials.Contains(x.JetfSerial))
                        .ToList()
                        .GroupBy(x => x.JetfSerial.TrimEnd(), StringComparer.OrdinalIgnoreCase)
                        .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
                    var collectibleRows = new List<SeaShenzhenFeeDownloadRow>();

                    foreach (var row in uploadRows)
                    {
                        var key = row.JetfSerial.Trim();
                        SeaShenzhenOriginalEntity entity;
                        if (existingMap.TryGetValue(key, out entity))
                        {
                            ApplyRow(entity, row, dataDate);
                            entity.IsHctSuccess = false;
                            // 重新上傳後資料可能已修正，重新計算傳送次數。
                            entity.HctSendCount = 0;
                            entity.ModifiedUser = userId;
                            entity.ModifiedTime = now;
                            updateCount++;
                        }
                        else
                        {
                            entity = new SeaShenzhenOriginalEntity
                            {
                                JetfSerial = key,
                                CreatedUser = userId,
                                CreatedTime = now
                            };
                            ApplyRow(entity, row, dataDate);
                            JetfDb.SeaShenzhenOriginals.Add(entity);
                            insertCount++;
                        }

                        if (row.Cc.HasValue)
                        {
                            collectibleRows.Add(SeaShenzhenCodTransfer.CreateOriginalRow(entity, row.Cc.Value));
                        }
                    }

                    AddMissingClearanceDates(uploadRows, dataDate, userId, now);
                    JetfDb.SaveChanges();
                    deleteCodCount = SeaShenzhenCodTransfer.SyncOriginalRows(JetfDb, collectibleRows, dataDate);
                    transaction.Commit();
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }

            return new SaveResult
            {
                InsertCount = insertCount,
                UpdateCount = updateCount,
                DeleteCodCount = deleteCodCount
            };
        }

        /// <summary>
        /// 每個新主號取本次上傳第一列的報關行，重傳時保留既有主號的所有欄位。
        /// </summary>
        private void AddMissingClearanceDates(IEnumerable<SeaShenzhenOriginalUploadRow> uploadRows, DateTime dataDate,
            string userId, DateTime now)
        {
            var groups = uploadRows
                .Where(x => !string.IsNullOrWhiteSpace(x.MainNumber))
                .GroupBy(x => x.MainNumber.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (groups.Count == 0)
            {
                return;
            }

            var mainNumbers = groups.Select(g => g.Key).ToList();
            var existing = JetfDb.SeaShenzhenClearanceDates
                .AsNoTracking()
                .Where(x => mainNumbers.Contains(x.MainNumber))
                .Select(x => x.MainNumber)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            JetfDb.SeaShenzhenClearanceDates.AddRange(groups
                .Where(g => !existing.Contains(g.Key))
                .Select(g => new SeaShenzhenClearanceDateEntity
                {
                    MainNumber = g.Key,
                    DataDate = dataDate.Date,
                    DataType = g.First().DataType.Value,
                    CreatedUser = userId,
                    CreatedTime = now
                }));
        }

        /// <summary>
        /// 將單列上傳資料套用到 SeaShenzhenOriginal 實體。
        /// </summary>
        private void ApplyRow(SeaShenzhenOriginalEntity entity, SeaShenzhenOriginalUploadRow row, DateTime dataDate)
        {
            entity.DataDate = dataDate.Date;
            entity.DataType = row.DataType.Value;
            entity.TrackingNo = NullIfEmpty(row.TrackingNo);
            entity.MainNumber = NullIfEmpty(row.MainNumber);
            entity.BlNo = NullIfEmpty(row.BlNo);
            entity.OrderNo = NullIfEmpty(row.OrderNo);
            entity.JetfSerial = row.JetfSerial.Trim();
            entity.TransTime = row.TransTime;
            entity.TransName = NullIfEmpty(row.TransName);
            entity.Importer = NullIfEmpty(row.Importer);
            entity.ImporterAddress = NullIfEmpty(row.ImporterAddress);
            entity.ImporterPhone = NullIfEmpty(row.ImporterPhone);
            entity.ItemName = NullIfEmpty(row.ItemName);
            entity.Cc = row.Cc;
            entity.Quantity = row.Quantity;
            entity.Volume = row.Volume;
            entity.Gw = row.Gw.Value;
            entity.DlvGw = CalculateDlvGw(row.Volume);
            entity.Memo = NullIfEmpty(row.Memo);
            entity.Claimant = NullIfEmpty(row.Claimant);
            entity.TaxPayment = row.TaxPayment;
            entity.IsHct = string.Equals(NullIfEmpty(row.TransName), HctTransName, StringComparison.Ordinal);
        }

        /// <summary>
        /// 以材積乘以 10 計算傳給物流的重量。
        /// 材積為 1 時以 0.5 計算、材積為 5 時以 4 計算，其餘以原材積計算。
        /// </summary>
        private decimal CalculateDlvGw(decimal? volume)
        {
            if (!volume.HasValue)
            {
                throw new InvalidOperationException("材積不可為空");
            }

            var dlvVolume = volume.Value;
            if (dlvVolume == 1m)
            {
                dlvVolume = 0.5m;
            }
            else if (dlvVolume == 5m)
            {
                dlvVolume = 4m;
            }

            return dlvVolume * 10m;
        }

        /// <summary>
        /// 將欄位驗證失敗原因追加到指定列資料。
        /// </summary>
        private void AddValidationError(SeaShenzhenOriginalUploadRow item, string fieldName, string reason)
        {
            item.UploadStatus = "失敗";

            var fieldNames = string.IsNullOrWhiteSpace(item.FailFieldName)
                ? new List<string>()
                : item.FailFieldName.Split(new[] { '、' }, StringSplitOptions.RemoveEmptyEntries).ToList();

            if (!fieldNames.Contains(fieldName))
            {
                fieldNames.Add(fieldName);
            }

            item.FailFieldName = string.Join("、", fieldNames);

            if (!string.IsNullOrWhiteSpace(item.FailReason))
            {
                item.FailReason += "；";
            }

            item.FailReason += $"{fieldName}：{reason}";
        }

        /// <summary>
        /// 依欄位名稱取得 Excel 儲存格文字。
        /// </summary>
        private string GetCellValue(IRow row, Dictionary<string, int> headerMap, string headerName)
        {
            return headerMap.ContainsKey(headerName)
                ? row.GetCellData(headerMap[headerName]).Trim()
                : string.Empty;
        }

        /// <summary>
        /// 判斷 Excel 列是否為空白列。
        /// </summary>
        private bool IsEmptyRow(SeaShenzhenOriginalUploadRow item, string volumeText)
        {
            return string.IsNullOrWhiteSpace(item.TrackingNo)
                && string.IsNullOrWhiteSpace(item.MainNumber)
                && string.IsNullOrWhiteSpace(item.BlNo)
                && string.IsNullOrWhiteSpace(item.OrderNo)
                && string.IsNullOrWhiteSpace(item.JetfSerial)
                && string.IsNullOrWhiteSpace(item.TransTimeText)
                && string.IsNullOrWhiteSpace(item.TransName)
                && string.IsNullOrWhiteSpace(item.Importer)
                && string.IsNullOrWhiteSpace(item.ImporterAddress)
                && string.IsNullOrWhiteSpace(item.ImporterPhone)
                && string.IsNullOrWhiteSpace(item.ItemName)
                && string.IsNullOrWhiteSpace(item.CcText)
                && string.IsNullOrWhiteSpace(item.QuantityText)
                && string.IsNullOrWhiteSpace(volumeText)
                && string.IsNullOrWhiteSpace(item.GwText)
                && string.IsNullOrWhiteSpace(item.Memo)
                && string.IsNullOrWhiteSpace(item.Claimant)
                && string.IsNullOrWhiteSpace(item.TaxPayment)
                && string.IsNullOrWhiteSpace(item.DataTypeText);
        }

        /// <summary>
        /// 將文字或 Excel 日期欄位轉成 nullable DateTime。
        /// </summary>
        private DateTime? ParseNullableDate(IRow row, int cellIndex, string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            var cell = row.GetCell(cellIndex);
            if (cell != null && cell.CellType == CellType.Numeric)
            {
                if (cell.IsDateCell())
                {
                    return cell.DateCellValue;
                }

                return DateTime.FromOADate(cell.NumericCellValue);
            }

            DateTime dateValue;
            if (DateTime.TryParse(text, out dateValue))
            {
                return dateValue;
            }

            return null;
        }

        /// <summary>
        /// 將文字轉成 nullable int。
        /// </summary>
        private int? ParseNullableInt(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            int intValue;
            if (int.TryParse(text, NumberStyles.Any, CultureInfo.CurrentCulture, out intValue)
                || int.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out intValue))
            {
                return intValue;
            }

            decimal decimalValue;
            if ((decimal.TryParse(text, NumberStyles.Any, CultureInfo.CurrentCulture, out decimalValue)
                || decimal.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out decimalValue))
                && decimal.Truncate(decimalValue) == decimalValue)
            {
                return Convert.ToInt32(decimalValue);
            }

            return null;
        }

        /// <summary>
        /// 將文字轉成 nullable decimal。
        /// </summary>
        private decimal? ParseNullableDecimal(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            decimal decimalValue;
            if (decimal.TryParse(text, NumberStyles.Any, CultureInfo.CurrentCulture, out decimalValue)
                || decimal.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out decimalValue))
            {
                return decimalValue;
            }

            return null;
        }

        /// <summary>
        /// 材積與重量保留兩位小數，第三位以後直接捨去，不進位。
        /// </summary>
        private static decimal? KeepTwoDecimals(decimal? value)
        {
            return value.HasValue ? decimal.Round(value.Value, 2, MidpointRounding.ToZero) : (decimal?)null;
        }

        /// <summary>
        /// 將空白字串正規化為 null。
        /// </summary>
        private string NullIfEmpty(string text)
        {
            return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
        }

        /// <summary>
        /// 將查詢輸入的日期文字轉成只有日期的 DateTime。
        /// </summary>
        private DateTime? ParseDateOnly(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            DateTime dateValue;
            if (DateTime.TryParse(text, out dateValue))
            {
                return dateValue.Date;
            }

            return null;
        }

        /// <summary>
        /// 將稅金支付方式代碼轉成顯示用中文。
        /// </summary>
        private static string GetTaxPaymentDescription(string taxPayment)
        {
            var parsedValue = EnumerableExtensions.ParseNullableCode<ShenzhenTaxPayment>(taxPayment);
            return parsedValue.HasValue ? parsedValue.Value.ToDescription() : string.Empty;
        }

        private class SaveResult
        {
            public int InsertCount { get; set; }
            public int UpdateCount { get; set; }

            /// <summary>
            /// 因到付款為 0 而刪除的未銷帳到付款資料筆數。
            /// </summary>
            public int DeleteCodCount { get; set; }
        }
    }
}
