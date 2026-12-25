using NPOI.HSSF.UserModel;
using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using System;
using System.IO;

namespace Service.Tests.Support
{
    /// <summary>以程式建立測試用的 Excel，不需要在版本庫存放含真實資料的檔案。</summary>
    internal static class Workbooks
    {
        /// <summary>建立單一工作表的 xlsx；null 代表不建立儲存格。</summary>
        public static MemoryStream Xlsx(string sheetName, params object[][] rows) => Create(new XSSFWorkbook(), sheetName, rows);

        /// <summary>建立單一工作表的 xls；null 代表不建立儲存格。</summary>
        public static MemoryStream Xls(string sheetName, params object[][] rows) => Create(new HSSFWorkbook(), sheetName, rows);

        /// <summary>在工作表指定位置寫入值，日期會套用日期格式。</summary>
        public static void Set(ISheet sheet, int rowIndex, int columnIndex, object value)
        {
            var row = sheet.GetRow(rowIndex) ?? sheet.CreateRow(rowIndex);
            var cell = row.GetCell(columnIndex) ?? row.CreateCell(columnIndex);
            switch (value)
            {
                case string text:
                    cell.SetCellValue(text);
                    break;
                case DateTime date:
                    var style = sheet.Workbook.CreateCellStyle();
                    style.DataFormat = sheet.Workbook.CreateDataFormat().GetFormat("yyyy/mm/dd");
                    cell.CellStyle = style;
                    cell.SetCellValue(date);
                    break;
                case bool flag:
                    cell.SetCellValue(flag);
                    break;
                default:
                    cell.SetCellValue(Convert.ToDouble(value));
                    break;
            }
        }

        /// <summary>輸出成可重新讀取的串流。</summary>
        public static MemoryStream ToStream(IWorkbook workbook)
        {
            using (var buffer = new MemoryStream())
            {
                workbook.Write(buffer);
                return new MemoryStream(buffer.ToArray());
            }
        }

        /// <summary>將 xlsx 存到暫存資料夾並回傳路徑，供只接受檔案路徑的解析方法使用。</summary>
        public static string Save(TemporaryDirectory directory, params object[][] rows)
        {
            var path = directory.Combine($"{Guid.NewGuid():N}.xlsx");
            using (var stream = Xlsx("工作表1", rows))
                File.WriteAllBytes(path, stream.ToArray());
            return path;
        }

        private static MemoryStream Create(IWorkbook workbook, string sheetName, object[][] rows)
        {
            var sheet = workbook.CreateSheet(sheetName);
            for (var rowIndex = 0; rowIndex < rows.Length; rowIndex++)
            {
                for (var columnIndex = 0; columnIndex < rows[rowIndex].Length; columnIndex++)
                {
                    if (rows[rowIndex][columnIndex] != null)
                        Set(sheet, rowIndex, columnIndex, rows[rowIndex][columnIndex]);
                }
            }

            return ToStream(workbook);
        }
    }
}
