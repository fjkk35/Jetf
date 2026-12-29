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
    /// 新遞轉棧板配送的新增、修改、輸入紀錄查詢與貨件轉棧板配送查詢服務。
    /// </summary>
    public class SeaShenzhenPalletDeliveryService : _BaseService
    {
        private readonly ICurrentUser _currentUser;

        /// <summary>
        /// 貨件轉棧板配送匯出欄位，順序需與 CreateShipmentWorkbook 寫入順序一致。
        /// </summary>
        private static readonly string[] ShipmentHeaders =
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
            "棧板費"
        };

        /// <summary>
        /// 多筆託運單號的分隔字元，以換行為主，也接受直接貼上的逗號、Tab 與空白。
        /// </summary>
        private static readonly char[] JetfSerialSeparators = { '\r', '\n', ',', '\t', ' ' };

        public SeaShenzhenPalletDeliveryService(JetfDbContext jetfDbContext, DataCenterDbContext dataCenterDbContext, ICurrentUser currentUser)
            : base(jetfDbContext, dataCenterDbContext)
        {
            _currentUser = currentUser;
        }

        /// <summary>
        /// 新增一筆轉棧板配送，並在同一交易內同步到付款應收未收明細；同一派送單號只能新增一次。
        /// </summary>
        public ResponseModel Create(SeaShenzhenPalletDeliveryCreateRequest request)
        {
            SeaShenzhenPalletDeliveryEntity entity;
            var errorMessage = ValidateRequest(request ?? new SeaShenzhenPalletDeliveryCreateRequest(), out entity);
            if (errorMessage != null)
            {
                return new ResponseModel(errorMessage);
            }

            if (JetfDb.SeaShenzhenPalletDeliveries.Any(x => x.JetfSerial == entity.JetfSerial))
            {
                return new ResponseModel($"派送單號 {entity.JetfSerial} 已新增過轉棧板配送，請使用修改");
            }

            entity.CreatedUser = _currentUser.UserId;
            entity.CreatedTime = DateTime.Now;

            using (var transaction = JetfDb.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                JetfDb.SeaShenzhenPalletDeliveries.Add(entity);
                JetfDb.SaveChanges();
                SyncReceivableCod(entity);
                transaction.Commit();
            }

            return new ResponseModel
            {
                msg = $"派送單號 {entity.JetfSerial} 新增成功"
            };
        }

        /// <summary>
        /// 修改一筆轉棧板配送的金額並記錄修改人員與修改時間，並在同一交易內同步到付款應收未收明細。
        /// 派送單號不可修改，避免原單號的到付款金額無法還原；輸入時間與輸入人員維持原值。
        /// </summary>
        public ResponseModel Update(SeaShenzhenPalletDeliveryUpdateRequest request)
        {
            request = request ?? new SeaShenzhenPalletDeliveryUpdateRequest();

            var entity = JetfDb.SeaShenzhenPalletDeliveries.FirstOrDefault(x => x.Id == request.Id);
            if (entity == null)
            {
                return new ResponseModel("轉棧板配送資料不存在");
            }

            SeaShenzhenPalletDeliveryEntity validated;
            var errorMessage = ValidateRequest(request, out validated);
            if (errorMessage != null)
            {
                return new ResponseModel(errorMessage);
            }

            if (validated.JetfSerial != entity.JetfSerial)
            {
                return new ResponseModel("派送單號不可修改");
            }

            entity.HctPalletFee = validated.HctPalletFee;
            entity.ShenzhenAgreedPalletFee = validated.ShenzhenAgreedPalletFee;
            entity.Cod = validated.Cod;
            entity.UpdatedUser = _currentUser.UserId;
            entity.UpdatedTime = DateTime.Now;

            using (var transaction = JetfDb.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                JetfDb.SaveChanges();
                SyncReceivableCod(entity);
                transaction.Commit();
            }

            return new ResponseModel
            {
                msg = $"派送單號 {entity.JetfSerial} 修改成功"
            };
        }

        /// <summary>
        /// 以轉棧板配送的新竹代收金額同步到付款應收未收明細。
        /// 正額新增或更新應收款，零元刪除同貨號未銷帳且未關聯物流銷帳紀錄的新遞應收款。
        /// 需在呼叫端的 Serializable 交易內執行。
        /// </summary>
        private void SyncReceivableCod(SeaShenzhenPalletDeliveryEntity palletDelivery)
        {
            var original = JetfDb.SeaShenzhenOriginals
                .AsNoTracking()
                .First(x => x.JetfSerial == palletDelivery.JetfSerial);

            SeaShenzhenCodTransfer.SyncOriginalRows(
                JetfDb,
                new[] { SeaShenzhenCodTransfer.CreateOriginalRow(original, palletDelivery.Cod) },
                original.DataDate);
        }

        /// <summary>
        /// 新增或修改轉棧板配送時，所有欄位必填，派送單號須存在於新遞託運資料。
        /// 兩項棧板費須為正整數，新竹代收金額可為 0 或正整數。
        /// 驗證通過時輸出驗證後的資料並回傳 null，否則回傳錯誤訊息。
        /// </summary>
        private string ValidateRequest(SeaShenzhenPalletDeliveryCreateRequest request, out SeaShenzhenPalletDeliveryEntity entity)
        {
            entity = null;

            var errors = new List<string>();
            var jetfSerial = NullIfEmpty(request.JetfSerial);
            if (jetfSerial == null)
            {
                errors.Add("派送單號必填");
            }

            var hctPalletFee = ParseFee(request.HctPalletFeeText, "新竹物流棧板費", errors);
            var shenzhenAgreedPalletFee = ParseFee(request.ShenzhenAgreedPalletFeeText, "新遞同意棧板費", errors);
            var cod = ParseFee(request.CodText, "新竹代收金額", errors, allowZero: true);

            if (errors.Any())
            {
                return string.Join("；", errors);
            }

            // 欄位格式都正確才查詢託運資料；以託運資料中的單號寫入，避免大小寫不一致。
            var originalJetfSerial = JetfDb.SeaShenzhenOriginals
                .AsNoTracking()
                .Where(x => x.JetfSerial == jetfSerial)
                .Select(x => x.JetfSerial)
                .FirstOrDefault();

            if (originalJetfSerial == null)
            {
                return $"派送單號 {jetfSerial} 不存在於新遞託運資料";
            }

            entity = new SeaShenzhenPalletDeliveryEntity
            {
                JetfSerial = originalJetfSerial.Trim(),
                HctPalletFee = hctPalletFee.Value,
                ShenzhenAgreedPalletFee = shenzhenAgreedPalletFee.Value,
                Cod = cod.Value
            };

            return null;
        }

        /// <summary>
        /// 依輸入日期區間及派送單號查詢轉棧板配送輸入紀錄，依輸入時間由新到舊排序。
        /// </summary>
        public SeaShenzhenPalletDeliveryQueryResponse GetData(SeaShenzhenPalletDeliveryQueryRequest request)
        {
            request = request ?? new SeaShenzhenPalletDeliveryQueryRequest();

            var pageIndex = request.PageIndex > 0 ? request.PageIndex : 1;
            var pageSize = request.PageSize > 0 ? request.PageSize : 10;
            pageSize = Math.Min(pageSize, 200);

            var startDate = ParseDateOnly(request.CreatedDateStart);
            var endDate = ParseDateOnly(request.CreatedDateEnd);
            var jetfSerial = request.JetfSerial?.Trim();

            var query = JetfDb.SeaShenzhenPalletDeliveries.AsNoTracking().AsQueryable();

            if (startDate.HasValue)
            {
                var start = startDate.Value;
                query = query.Where(x => x.CreatedTime >= start);
            }

            if (endDate.HasValue)
            {
                var endExclusive = endDate.Value.AddDays(1);
                query = query.Where(x => x.CreatedTime < endExclusive);
            }

            if (!string.IsNullOrEmpty(jetfSerial))
            {
                query = query.Where(x => x.JetfSerial.Contains(jetfSerial));
            }

            var totalCount = query.Count();
            var data = query
                .OrderByDescending(x => x.CreatedTime)
                .ThenByDescending(x => x.Id)
                .Skip((pageIndex - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new SeaShenzhenPalletDeliveryQueryRow
                {
                    Id = x.Id,
                    JetfSerial = x.JetfSerial,
                    HctPalletFee = x.HctPalletFee,
                    ShenzhenAgreedPalletFee = x.ShenzhenAgreedPalletFee,
                    Cod = x.Cod,
                    CreatedTime = x.CreatedTime,
                    CreatedUser = x.CreatedUser,
                    UpdatedTime = x.UpdatedTime,
                    UpdatedUser = x.UpdatedUser
                })
                .ToList();

            return new SeaShenzhenPalletDeliveryQueryResponse
            {
                TotalCount = totalCount,
                Data = data
            };
        }

        /// <summary>
        /// 依多筆託運單號查詢貨件轉棧板配送資料，結果在記憶體中分頁。
        /// </summary>
        public SeaShenzhenPalletDeliveryShipmentQueryResponse GetShipmentData(SeaShenzhenPalletDeliveryShipmentQueryRequest request)
        {
            request = request ?? new SeaShenzhenPalletDeliveryShipmentQueryRequest();

            var pageIndex = request.PageIndex > 0 ? request.PageIndex : 1;
            var pageSize = request.PageSize > 0 ? request.PageSize : 10;
            pageSize = Math.Min(pageSize, 200);

            var result = BuildShipmentResult(request.JetfSerialList);
            result.Data = result.Data
                .Skip((pageIndex - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            return result;
        }

        /// <summary>
        /// 匯出貨件轉棧板配送查詢結果。
        /// </summary>
        public byte[] ExportShipmentExcel(SeaShenzhenPalletDeliveryShipmentQueryRequest request)
        {
            var result = BuildShipmentResult(request?.JetfSerialList);
            if (result.Data.Count == 0)
            {
                throw new Exception("查無貨件轉棧板配送資料");
            }

            var workbook = CreateShipmentWorkbook(result.Data);
            using (var stream = new MemoryStream())
            {
                workbook.Write(stream);
                return stream.ToArray();
            }
        }

        /// <summary>
        /// 依託運單號的輸入順序查詢託運資料。查詢與匯出的棧板費均採用新遞同意棧板費。
        /// 沒有轉棧板配送紀錄或託運資料的單號不列入結果。
        /// </summary>
        private SeaShenzhenPalletDeliveryShipmentQueryResponse BuildShipmentResult(string jetfSerialList)
        {
            var jetfSerials = ParseJetfSerials(jetfSerialList);
            if (jetfSerials.Count == 0)
            {
                throw new Exception("請輸入託運單號");
            }

            var palletFeeMap = JetfDb.SeaShenzhenPalletDeliveries
                .AsNoTracking()
                .WhereBulkContains(JetfDb, jetfSerials, x => x.JetfSerial, x => x)
                .ToDictionary(x => x.JetfSerial.Trim(), x => x.ShenzhenAgreedPalletFee);

            var originalMap = new Dictionary<string, List<SeaShenzhenOriginalEntity>>();
            if (palletFeeMap.Count > 0)
            {
                originalMap = JetfDb.SeaShenzhenOriginals
                    .AsNoTracking()
                    .WhereBulkContains(JetfDb, palletFeeMap.Keys.ToList(), x => x.JetfSerial, x => x)
                    .GroupBy(x => x.JetfSerial.Trim())
                    .ToDictionary(g => g.Key, g => g.OrderBy(x => x.Id).ToList());
            }

            var rows = new List<SeaShenzhenPalletDeliveryShipmentRow>();
            foreach (var jetfSerial in jetfSerials)
            {
                int palletFee;
                List<SeaShenzhenOriginalEntity> originals;
                if (!palletFeeMap.TryGetValue(jetfSerial, out palletFee) || !originalMap.TryGetValue(jetfSerial, out originals))
                {
                    continue;
                }

                rows.AddRange(originals.Select(x => CreateShipmentRow(x, palletFee)));
            }

            return new SeaShenzhenPalletDeliveryShipmentQueryResponse
            {
                TotalCount = rows.Count,
                Data = rows
            };
        }

        /// <summary>
        /// 將託運資料轉成貨件轉棧板配送列資料。
        /// </summary>
        private static SeaShenzhenPalletDeliveryShipmentRow CreateShipmentRow(SeaShenzhenOriginalEntity original, int palletFee)
        {
            return new SeaShenzhenPalletDeliveryShipmentRow
            {
                Id = original.Id,
                TrackingNo = original.TrackingNo,
                BlNo = original.BlNo,
                OrderNo = original.OrderNo,
                JetfSerial = original.JetfSerial,
                TransTimeText = original.TransTime.HasValue ? original.TransTime.Value.ToString("yyyy-MM-dd HH:mm:ss") : string.Empty,
                TransName = original.TransName,
                Importer = original.Importer,
                ImporterAddress = original.ImporterAddress,
                ImporterPhone = original.ImporterPhone,
                ItemName = original.ItemName,
                Cc = original.Cc,
                Quantity = original.Quantity,
                Volume = original.Volume,
                Gw = original.Gw,
                Memo = original.Memo,
                Claimant = original.Claimant,
                TaxPayment = GetTaxPaymentDescription(original.TaxPayment),
                PalletFee = palletFee
            };
        }

        /// <summary>
        /// 建立貨件轉棧板配送匯出 Excel。
        /// </summary>
        private static IWorkbook CreateShipmentWorkbook(IEnumerable<SeaShenzhenPalletDeliveryShipmentRow> rows)
        {
            var workbook = new XSSFWorkbook();
            var sheet = workbook.CreateSheet("貨件轉棧板配送查詢");
            var headerStyle = NpoiStyle.CreateHeaderStyle(workbook);
            var dataStyle = NpoiStyle.CreateDataStyle(workbook);

            var headerRow = sheet.CreateRow(0);
            NpoiCell.CreateHeaderCells(headerRow, ShipmentHeaders, headerStyle);

            var rowIndex = 1;
            foreach (var item in rows)
            {
                var row = sheet.CreateRow(rowIndex++);
                var column = 0;
                NpoiCell.CreateCell(row, column++, item.TrackingNo, dataStyle);
                NpoiCell.CreateCell(row, column++, item.BlNo, dataStyle);
                NpoiCell.CreateCell(row, column++, item.OrderNo, dataStyle);
                NpoiCell.CreateCell(row, column++, item.JetfSerial, dataStyle);
                NpoiCell.CreateCell(row, column++, item.TransTimeText, dataStyle);
                NpoiCell.CreateCell(row, column++, item.TransName, dataStyle);
                NpoiCell.CreateCell(row, column++, item.Importer, dataStyle);
                NpoiCell.CreateCell(row, column++, item.ImporterAddress, dataStyle);
                NpoiCell.CreateCell(row, column++, item.ImporterPhone, dataStyle);
                NpoiCell.CreateCell(row, column++, item.ItemName, dataStyle);
                NpoiCell.CreateDoubleCell(row, column++, item.Cc, dataStyle);
                NpoiCell.CreateIntCell(row, column++, item.Quantity, dataStyle);
                NpoiCell.CreateDoubleCell(row, column++, item.Volume.HasValue ? (double?)Convert.ToDouble(item.Volume.Value) : null, dataStyle);
                NpoiCell.CreateDoubleCell(row, column++, Convert.ToDouble(item.Gw), dataStyle);
                NpoiCell.CreateCell(row, column++, item.Memo, dataStyle);
                NpoiCell.CreateCell(row, column++, item.Claimant, dataStyle);
                NpoiCell.CreateCell(row, column++, item.TaxPayment, dataStyle);
                NpoiCell.CreateIntCell(row, column, item.PalletFee, dataStyle);
            }

            for (var index = 0; index < ShipmentHeaders.Length; index++)
            {
                sheet.AutoSizeColumn(index);
                if (sheet.GetColumnWidth(index) < 3000)
                {
                    sheet.SetColumnWidth(index, 3000);
                }
            }

            return workbook;
        }

        /// <summary>
        /// 將輸入的多筆託運單號拆成不重複清單，保留輸入順序。
        /// </summary>
        private static List<string> ParseJetfSerials(string jetfSerialList)
        {
            return (jetfSerialList ?? string.Empty)
                .Split(JetfSerialSeparators, StringSplitOptions.RemoveEmptyEntries)
                .Select(x => x.Trim())
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct()
                .ToList();
        }

        /// <summary>
        /// 驗證必填的整數金額。僅新竹代收金額允許為零，驗證失敗時記錄錯誤並回傳 null。
        /// </summary>
        private static int? ParseFee(string text, string fieldName, List<string> errors, bool allowZero = false)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                errors.Add($"{fieldName}必填");
                return null;
            }

            int value;
            if (!int.TryParse(text.Trim(), NumberStyles.Integer | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out value))
            {
                errors.Add($"{fieldName}需為整數");
                return null;
            }

            if (value < 0 || (!allowZero && value == 0))
            {
                errors.Add(allowZero ? $"{fieldName}不可小於 0" : $"{fieldName}需大於 0");
                return null;
            }

            return value;
        }

        /// <summary>
        /// 將查詢輸入的日期文字轉成只有日期的 DateTime；空白回傳 null，格式錯誤則拋出例外。
        /// </summary>
        private static DateTime? ParseDateOnly(string text)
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

            throw new Exception("日期格式錯誤");
        }

        /// <summary>
        /// 將空白字串正規化為 null。
        /// </summary>
        private static string NullIfEmpty(string text)
        {
            return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
        }

        /// <summary>
        /// 將稅金支付方式代碼轉成顯示用中文。
        /// </summary>
        private static string GetTaxPaymentDescription(string taxPayment)
        {
            var parsedValue = EnumerableExtensions.ParseNullableCode<ShenzhenTaxPayment>(taxPayment);
            return parsedValue.HasValue ? parsedValue.Value.ToDescription() : string.Empty;
        }
    }
}
