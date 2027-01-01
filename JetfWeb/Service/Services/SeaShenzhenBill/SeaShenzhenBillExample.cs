using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using Service.Extensions;
using System;
using System.IO;

namespace Service.Services.SeaShenzhenBill
{
    /// <summary>
    /// 新遞帳單的上傳檔範例，由程式產生，不讀取實體檔案。
    /// </summary>
    public static class SeaShenzhenBillExample
    {
        /// <summary>
        /// 範例資料，順序需與 SeaShenzhenBillReader.RequiredHeaders 一致。
        /// </summary>
        private static readonly object[] Values =
        {
            "123456",
            "01",
            "1",
            "20261201",
            "1234567890",
            "0",
            "0",
            "台北",
            "範例出貨人",
            "台中",
            "範例收貨人",
            1,
            50,
            90,
            0,
            0,
            0,
            0,
            44,
            134,
            "2026120001",
            "EXAMPLE0001",
            "元付",
            "範例客戶",
            "台北"
        };

        /// <summary>
        /// 建立含標題列與一筆範例資料的 xlsx。
        /// </summary>
        public static byte[] Create()
        {
            var workbook = new XSSFWorkbook();
            var sheet = workbook.CreateSheet("新遞帳單");
            var textStyle = NpoiStyle.CreateDataStyle(workbook);
            var numberStyle = NpoiStyle.CreateDataStyle(workbook, HorizontalAlignment.Right);
            var headers = SeaShenzhenBillReader.RequiredHeaders;
            NpoiCell.CreateHeaderCells(sheet.CreateRow(0), headers, NpoiStyle.CreateHeaderStyle(workbook));

            var row = sheet.CreateRow(1);
            for (var index = 0; index < headers.Length; index++)
            {
                if (Values[index] is int number)
                {
                    NpoiCell.CreateIntCell(row, index, number, numberStyle);
                }
                else
                {
                    NpoiCell.CreateCell(row, index, (string)Values[index], textStyle);
                }

                // 中文標題一個字約占兩個字元寬。
                sheet.SetColumnWidth(index, Math.Max(headers[index].Length * 2 + 4, 14) * 256);
            }

            sheet.CreateFreezePane(0, 1);
            using (var stream = new MemoryStream())
            {
                workbook.Write(stream);
                return stream.ToArray();
            }
        }
    }
}
