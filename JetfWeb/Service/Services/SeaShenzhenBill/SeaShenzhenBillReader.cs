using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using Service.Data;
using Service.Extensions;
using Service.Services.SeaShenzhenBill.Domain;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Service.Services.SeaShenzhenBill
{
    /// <summary>
    /// 讀取並檢查新竹物流的請款明細 Excel，不連線資料庫。
    /// </summary>
    public static class SeaShenzhenBillReader
    {
        /// <summary>上傳檔需包含的欄位，範例檔依此順序產生。</summary>
        internal static readonly string[] RequiredHeaders =
        {
            "請款客代_主代號",
            "請款客代_次代號",
            "請款客代_檢查碼",
            "發送日",
            "明細表號",
            "明細表號次代號",
            "明細表號修正碼",
            "發送站",
            "出貨人",
            "到著站",
            "收貨人",
            "總件數",
            "總重量KG",
            "本款",
            "接費",
            "送費",
            "特服費",
            "聯運費",
            "附加費用",
            "請款金額",
            "請款書號碼",
            "客戶用傳票_管理號碼",
            "明細表種類",
            "客戶名稱",
            "請款站所"
        };

        /// <summary>必填的數字欄位。</summary>
        private static readonly string[] NumberHeaders =
        {
            "總件數",
            "總重量KG",
            "本款",
            "接費",
            "送費",
            "特服費",
            "聯運費",
            "附加費用",
            "請款金額"
        };

        private static readonly string[] DateFormats = { "yyyyMMdd", "yyyy/M/d", "yyyy-M-d", "yyyy-MM-dd HH:mm:ss" };

        /// <summary>
        /// 讀取第一個工作表。
        /// </summary>
        /// <param name="filePath">xlsx 檔案路徑。</param>
        /// <returns>檢查通過的明細與未通過的列。</returns>
        /// <exception cref="InvalidDataException">找不到標題列或缺少欄位。</exception>
        public static SeaShenzhenBillUploadData Read(string filePath)
        {
            using (var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read))
            {
                var sheet = new XSSFWorkbook(stream).GetSheetAt(0);
                var columns = FindColumns(sheet, out var headerRowIndex);
                var result = new SeaShenzhenBillUploadData();
                var serials = new List<(int RowNo, string JetfSerial)>();

                for (var index = headerRowIndex + 1; index <= sheet.LastRowNum; index++)
                {
                    var row = sheet.GetRow(index);
                    // 略過全部欄位都空白的列。
                    if (row == null || columns.Values.All(column => row.GetCellData(column, false).Length == 0))
                    {
                        continue;
                    }

                    var serial = row.GetCellData(columns["明細表號"], false);
                    var errors = GetErrors(row, columns);
                    if (errors.Count > 0)
                    {
                        result.Errors.Add(CreateError(index + 1, serial, string.Join("；", errors)));
                    }
                    else
                    {
                        result.Bills.Add(ReadBill(row, columns));
                    }

                    // 格式錯誤的列也要比對明細表號是否重複，讓使用者一次看到全部錯誤。
                    serials.Add((index + 1, serial));
                }

                AddDuplicateErrors(result, serials);
                return result;
            }
        }

        /// <summary>
        /// 找出含有「明細表號」的標題列，並建立欄位名稱與欄位索引的對照。
        /// </summary>
        private static Dictionary<string, int> FindColumns(ISheet sheet, out int headerRowIndex)
        {
            for (var index = 0; index <= sheet.LastRowNum; index++)
            {
                var row = sheet.GetRow(index);
                if (row == null)
                {
                    continue;
                }

                var columns = new Dictionary<string, int>();
                for (var column = 0; column < row.LastCellNum; column++)
                {
                    var header = row.GetCellData(column, false);
                    if (RequiredHeaders.Contains(header))
                    {
                        columns.TryAdd(header, column);
                    }
                }

                // 標題列之前可能有其他說明文字，沒有「明細表號」就繼續往下找。
                if (!columns.ContainsKey("明細表號"))
                {
                    continue;
                }

                var missing = RequiredHeaders.Where(header => !columns.ContainsKey(header)).ToList();
                if (missing.Count > 0)
                {
                    throw new InvalidDataException($"Excel 欄位格式不正確，缺少欄位：{string.Join("、", missing)}");
                }

                headerRowIndex = index;
                return columns;
            }

            throw new InvalidDataException("Excel 欄位格式不正確，找不到「明細表號」欄位");
        }

        /// <summary>
        /// 依欄位順序檢查一列的內容，回傳全部錯誤；沒有時為空清單。
        /// </summary>
        private static List<string> GetErrors(IRow row, Dictionary<string, int> columns)
        {
            // 發送日可能是 Excel 日期，需依儲存格格式讀取；其他欄位直接讀取內容。
            return RequiredHeaders
                .Select(header => GetError(header, row.GetCellData(columns[header], header == "發送日")))
                .Where(error => error != null)
                .ToList();
        }

        /// <summary>
        /// 檢查一個欄位的必填與格式；正確時為 null。
        /// </summary>
        private static string GetError(string header, string text)
        {
            var isNumber = NumberHeaders.Contains(header);
            if (text.Length == 0)
            {
                return isNumber || header == "明細表號" || header == "發送日" ? $"{header}必填" : null;
            }

            if (header == "發送日")
            {
                return ParseDate(text).HasValue ? null : $"{header}格式錯誤";
            }

            if (isNumber)
            {
                var number = ParseNumber(text);
                if (!number.HasValue)
                {
                    return $"{header}需為數字";
                }

                var isInteger = number == decimal.Truncate(number.Value) && Math.Abs(number.Value) <= int.MaxValue;
                return header == "總件數" && !isInteger ? $"{header}需為整數" : null;
            }

            return null;
        }

        /// <summary>
        /// 將檢查通過的一列轉成請款明細。
        /// </summary>
        private static SeaShenzhenHctBillEntity ReadBill(IRow row, Dictionary<string, int> columns)
        {
            return new SeaShenzhenHctBillEntity
            {
                BillCustMainNo = row.GetCellData(columns["請款客代_主代號"], false),
                BillCustSubNo = row.GetCellData(columns["請款客代_次代號"], false),
                BillCustCheckNo = row.GetCellData(columns["請款客代_檢查碼"], false),
                ShipDate = ParseDate(row.GetCellData(columns["發送日"])).Value,
                JetfSerial = row.GetCellData(columns["明細表號"], false),
                SerialSubNo = row.GetCellData(columns["明細表號次代號"], false),
                SerialRevisionNo = row.GetCellData(columns["明細表號修正碼"], false),
                SendStation = row.GetCellData(columns["發送站"], false),
                Sender = row.GetCellData(columns["出貨人"], false),
                ArrivalStation = row.GetCellData(columns["到著站"], false),
                ReceiverName = row.GetCellData(columns["收貨人"], false),
                Quantity = (int)ParseNumber(row.GetCellData(columns["總件數"], false)).Value,
                Gw = ParseNumber(row.GetCellData(columns["總重量KG"], false)).Value,
                BaseFee = ParseNumber(row.GetCellData(columns["本款"], false)).Value,
                PickupFee = ParseNumber(row.GetCellData(columns["接費"], false)).Value,
                DeliveryFee = ParseNumber(row.GetCellData(columns["送費"], false)).Value,
                SpecialServiceFee = ParseNumber(row.GetCellData(columns["特服費"], false)).Value,
                IntermodalFee = ParseNumber(row.GetCellData(columns["聯運費"], false)).Value,
                AdditionalFee = ParseNumber(row.GetCellData(columns["附加費用"], false)).Value,
                BillAmount = ParseNumber(row.GetCellData(columns["請款金額"], false)).Value,
                BillNo = row.GetCellData(columns["請款書號碼"], false),
                CustomerRefNo = row.GetCellData(columns["客戶用傳票_管理號碼"], false),
                BillType = row.GetCellData(columns["明細表種類"], false),
                CustName = row.GetCellData(columns["客戶名稱"], false),
                BillStation = row.GetCellData(columns["請款站所"], false)
            };
        }

        /// <summary>
        /// 轉成日期，接受 20261201 這類文字與 Excel 日期；格式不正確時為 null。
        /// </summary>
        private static DateTime? ParseDate(string text)
        {
            return DateFormats.Select(format => text.ToDateTime(format)).FirstOrDefault(date => date.HasValue)?.Date;
        }

        /// <summary>
        /// 轉成數字，接受千分位；不是數字時為 null。
        /// </summary>
        private static decimal? ParseNumber(string text)
        {
            return decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var value) ? value : null;
        }

        /// <summary>
        /// 同一份檔案的明細表號不可重複，否則後面的列會覆蓋前面的金額。
        /// </summary>
        private static void AddDuplicateErrors(SeaShenzhenBillUploadData result, List<(int RowNo, string JetfSerial)> serials)
        {
            var duplicates = serials
                .Where(x => x.JetfSerial.Length > 0)
                .GroupBy(x => x.JetfSerial)
                .Where(group => group.Count() > 1);
            foreach (var group in duplicates)
            {
                var rows = string.Join("、", group.Select(x => x.RowNo));
                result.Errors.AddRange(group.Select(x => CreateError(x.RowNo, x.JetfSerial, $"明細表號在 Excel 內重複（第 {rows} 列）")));
            }

            result.Errors = result.Errors.OrderBy(x => x.RowNo).ToList();
        }

        private static SeaShenzhenBillUploadError CreateError(int rowNo, string jetfSerial, string reason)
        {
            return new SeaShenzhenBillUploadError
            {
                RowNo = rowNo,
                JetfSerial = jetfSerial,
                FailReason = reason
            };
        }
    }
}
