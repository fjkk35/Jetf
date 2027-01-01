using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using Service.Data;
using Service.Extensions;
using Service.Services.SeaShenzhenBill.Domain;
using System.Collections.Generic;
using System.IO;

namespace Service.Services.SeaShenzhenBill
{
    /// <summary>
    /// 新遞帳單的 Excel 內容。
    /// </summary>
    public sealed partial class SeaShenzhenBillService
    {
        /// <summary>
        /// 請款明細的欄位與欄寬（字數），順序需與 WriteBillSheet 寫入順序一致。
        /// </summary>
        private static readonly (string Header, int Width)[] BillColumns =
        {
            ("發送日", 13),
            ("明細表號", 15),
            ("客戶用傳票_管理號碼", 30),
            ("新遞重量", 12),
            ("新遞材積", 12),
            ("總件數", 10),
            ("總重量KG", 13),
            ("運費", 10),
            ("聯運費", 10),
            ("棧板費", 10),
            ("代收手續費", 14),
            ("小計", 10),
            ("新竹請款金額", 17),
            ("差額", 10)
        };

        /// <summary>
        /// 櫃務費明細的欄位與欄寬（字數），順序需與 WriteClearanceSheet 寫入順序一致。
        /// </summary>
        private static readonly (string Header, int Width)[] ClearanceColumns =
        {
            ("序號", 10),
            ("清關日期", 15),
            ("主號", 24),
            ("報關行", 14)
        };

        /// <summary>
        /// 產生帳單 Excel。
        /// </summary>
        /// <param name="rows">請款明細。</param>
        /// <param name="clearances">清關日期區間內的主號，已排序。</param>
        private static byte[] CreateFile(List<SeaShenzhenBillRow> rows, List<SeaShenzhenClearanceDateEntity> clearances)
        {
            var workbook = new XSSFWorkbook();
            var dateStyle = NpoiStyle.CreateDateTimeStyle(workbook, "yyyy-mm-dd");
            var textStyle = NpoiStyle.CreateDataStyle(workbook);
            var numberStyle = NpoiStyle.CreateDataStyle(workbook, HorizontalAlignment.Right);
            WriteBillSheet(CreateSheet(workbook, "請款明細", BillColumns), rows, dateStyle, textStyle, numberStyle);
            WriteClearanceSheet(CreateSheet(workbook, "櫃務費明細", ClearanceColumns), clearances, dateStyle, textStyle, numberStyle);

            using (var stream = new MemoryStream())
            {
                workbook.Write(stream);
                return stream.ToArray();
            }
        }

        /// <summary>
        /// 建立工作表與標題列，並凍結標題列。
        /// </summary>
        private static ISheet CreateSheet(IWorkbook workbook, string name, (string Header, int Width)[] columns)
        {
            var sheet = workbook.CreateSheet(name);
            var headerRow = sheet.CreateRow(0);
            var headerStyle = NpoiStyle.CreateHeaderStyle(workbook);
            for (var index = 0; index < columns.Length; index++)
            {
                NpoiCell.CreateCell(headerRow, index, columns[index].Header, headerStyle);
                sheet.SetColumnWidth(index, columns[index].Width * 256);
            }

            sheet.CreateFreezePane(0, 1);
            return sheet;
        }

        /// <summary>
        /// 寫入請款明細；沒有資料的金額與重量留空白。
        /// </summary>
        private static void WriteBillSheet(ISheet sheet, List<SeaShenzhenBillRow> rows, ICellStyle dateStyle, ICellStyle textStyle, ICellStyle numberStyle)
        {
            foreach (var item in rows)
            {
                var row = sheet.CreateRow(sheet.LastRowNum + 1);
                var column = 0;
                NpoiCell.CreateDateTimeCell(row, column++, item.ShipDate, dateStyle);
                NpoiCell.CreateCell(row, column++, item.JetfSerial, textStyle);
                NpoiCell.CreateCell(row, column++, item.CustomerRefNo, textStyle);
                NpoiCell.CreateDoubleCell(row, column++, (double?)item.ShenzhenGw, numberStyle);
                NpoiCell.CreateDoubleCell(row, column++, (double?)item.ShenzhenVolume, numberStyle);
                NpoiCell.CreateIntCell(row, column++, item.Quantity, numberStyle);
                NpoiCell.CreateDoubleCell(row, column++, (double)item.Gw, numberStyle);
                NpoiCell.CreateDoubleCell(row, column++, (double?)item.Freight, numberStyle);
                NpoiCell.CreateDoubleCell(row, column++, (double)item.IntermodalFee, numberStyle);
                NpoiCell.CreateDoubleCell(row, column++, (double)item.PalletFee, numberStyle);
                NpoiCell.CreateDoubleCell(row, column++, (double)item.CodFee, numberStyle);
                NpoiCell.CreateDoubleCell(row, column++, (double?)item.Subtotal, numberStyle);
                NpoiCell.CreateDoubleCell(row, column++, (double)item.BillAmount, numberStyle);
                NpoiCell.CreateDoubleCell(row, column, (double?)item.Difference, numberStyle);
            }
        }

        /// <summary>
        /// 寫入櫃務費明細，最後一列為主號筆數合計。
        /// </summary>
        private static void WriteClearanceSheet(ISheet sheet, List<SeaShenzhenClearanceDateEntity> clearances, ICellStyle dateStyle, ICellStyle textStyle, ICellStyle numberStyle)
        {
            foreach (var item in clearances)
            {
                var row = sheet.CreateRow(sheet.LastRowNum + 1);
                NpoiCell.CreateIntCell(row, 0, row.RowNum, numberStyle);
                NpoiCell.CreateDateTimeCell(row, 1, item.ClearanceDate, dateStyle);
                NpoiCell.CreateCell(row, 2, item.MainNumber, textStyle);
                NpoiCell.CreateCell(row, 3, item.DataType.ToDescription(), textStyle);
            }

            var totalRow = sheet.CreateRow(sheet.LastRowNum + 1);
            NpoiCell.CreateCell(totalRow, 0, "合計", textStyle);
            NpoiCell.CreateIntCell(totalRow, 2, clearances.Count, numberStyle);
        }
    }
}
