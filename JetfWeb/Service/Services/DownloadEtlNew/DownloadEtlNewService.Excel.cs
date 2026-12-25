using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using Service.Models.DownloadEtlNew;
using System.Collections.Generic;

namespace Service.Services.DownloadEtlNew
{
    /// <summary>空運物流代收檔的檔名與 Excel。</summary>
    public partial class DownloadEtlNewService
    {
        /// <summary>
        /// 建立空運代收報表活頁簿。
        /// </summary>
        /// <param name="rows">報表資料列。</param>
        /// <param name="includeErrorColumns">是否加入無客戶報表專用欄位。</param>
        /// <returns>空運代收報表活頁簿。</returns>
        public IWorkbook GetEtlWorkbook(IReadOnlyList<DownloadEtlNewReportItem> rows, bool includeErrorColumns)
        {
            var workbook = new XSSFWorkbook();
            var sheet = workbook.CreateSheet("報表");
            var row = sheet.CreateRow(0);
            row.CreateCell(0).SetCellValue("項次");
            row.CreateCell(1).SetCellValue("清關袋號");
            row.CreateCell(2).SetCellValue("運單號");
            row.CreateCell(3).SetCellValue("稅金");
            row.CreateCell(4).SetCellValue("納稅義務人");
            row.CreateCell(5).SetCellValue("電話");
            row.CreateCell(6).SetCellValue("派件公司");
            row.CreateCell(7).SetCellValue("稅金類別");
            if (includeErrorColumns)
            {
                row.CreateCell(8).SetCellValue("主號");
                row.CreateCell(9).SetCellValue("客戶");
            }

            sheet.SetColumnWidth(0, 3000);
            sheet.SetColumnWidth(1, 6000);
            sheet.SetColumnWidth(2, 6000);
            sheet.SetColumnWidth(3, 6000);
            sheet.SetColumnWidth(4, 6000);
            sheet.SetColumnWidth(5, 6000);
            sheet.SetColumnWidth(6, 6000);
            sheet.SetColumnWidth(7, 6000);
            if (includeErrorColumns)
            {
                sheet.SetColumnWidth(8, 6000);
                sheet.SetColumnWidth(9, 6000);
            }

            for (var i = 0; i < rows.Count; i++)
            {
                var item = rows[i];
                row = sheet.CreateRow(i + 1);
                row.CreateCell(0).SetCellValue(i + 1);
                row.CreateCell(1).SetCellValue(item.BagNumber ?? string.Empty);
                row.CreateCell(2).SetCellValue(item.DlvInv ?? string.Empty);
                row.CreateCell(3).SetCellValue(item.ToDlvCod);
                row.CreateCell(4).SetCellValue(item.Recipient ?? string.Empty);
                row.CreateCell(5).SetCellValue(item.RecPhone ?? string.Empty);
                row.CreateCell(6).SetCellValue(item.TransName ?? string.Empty);
                row.CreateCell(7).SetCellValue(_globalService.GetTaxType(item.IncludeTax ?? string.Empty));
                if (includeErrorColumns)
                {
                    row.CreateCell(8).SetCellValue(item.MainNumber ?? string.Empty);
                    row.CreateCell(9).SetCellValue(item.CustomerName ?? string.Empty);
                }
            }

            return workbook;
        }

        public IWorkbook GetEtlSpecialWorkbook(IReadOnlyList<DownloadEtlNewReportItem> rows)
        {
            var workbook = new XSSFWorkbook();
            var sheet = workbook.CreateSheet("報表");
            var row = sheet.CreateRow(0);
            row.CreateCell(0).SetCellValue("項次");
            row.CreateCell(1).SetCellValue("清關袋號");
            row.CreateCell(2).SetCellValue("運單號");
            row.CreateCell(3).SetCellValue("稅金1");
            row.CreateCell(4).SetCellValue("稅金2");
            row.CreateCell(5).SetCellValue("手續費");
            row.CreateCell(6).SetCellValue("到付款");
            row.CreateCell(7).SetCellValue("小計");
            row.CreateCell(8).SetCellValue("納稅義務人");
            row.CreateCell(9).SetCellValue("電話");
            row.CreateCell(10).SetCellValue("派件公司");
            row.CreateCell(11).SetCellValue("稅金類別");

            sheet.SetColumnWidth(0, 3000);
            sheet.SetColumnWidth(1, 6000);
            sheet.SetColumnWidth(2, 6000);
            sheet.SetColumnWidth(3, 6000);
            sheet.SetColumnWidth(4, 6000);
            sheet.SetColumnWidth(5, 6000);
            sheet.SetColumnWidth(6, 6000);
            sheet.SetColumnWidth(7, 6000);
            sheet.SetColumnWidth(8, 6000);
            sheet.SetColumnWidth(9, 6000);
            sheet.SetColumnWidth(10, 6000);
            sheet.SetColumnWidth(11, 6000);

            for (var i = 0; i < rows.Count; i++)
            {
                var item = rows[i];
                row = sheet.CreateRow(i + 1);
                row.CreateCell(0).SetCellValue(i + 1);
                row.CreateCell(1).SetCellValue(item.BagNumber ?? string.Empty);
                row.CreateCell(2).SetCellValue(item.DlvInv ?? string.Empty);
                row.CreateCell(3).SetCellValue(item.Tax1);
                row.CreateCell(4).SetCellValue(item.Tax2);
                row.CreateCell(5).SetCellValue(item.Fee);
                row.CreateCell(6).SetCellValue(item.Cod);
                row.CreateCell(7).SetCellValue(item.Tax1 + item.Tax2 + item.Fee + item.Cod);
                row.CreateCell(8).SetCellValue(item.Recipient ?? string.Empty);
                row.CreateCell(9).SetCellValue(item.RecPhone ?? string.Empty);
                row.CreateCell(10).SetCellValue(item.TransName ?? string.Empty);
                row.CreateCell(11).SetCellValue(_globalService.GetTaxType(item.IncludeTax ?? string.Empty));
            }

            return workbook;
        }

        /// <summary>
        /// 物流代收檔的檔名；時段與派件公司沒有對應的檔案時回傳空字串。
        /// </summary>
        /// <param name="dataDate">資料日期（yyyyMMdd）。</param>
        /// <param name="timeBetween">時段。</param>
        /// <param name="company">派件公司。</param>
        /// <returns>檔名，「票」前面由呼叫端補上筆數。</returns>
        public string GetEtlFileName(string dataDate, string timeBetween, string company)
        {
            var fileName = string.Empty;
            switch (timeBetween)
            {
                case "1":
                    if (company == "新竹物流")
                    {
                        fileName = string.Format("{0}-菜鳥新竹-票.xlsx", dataDate);
                    }
                    else if (company == "新瑞宅配")
                    {
                        fileName = string.Format("{0}-菜鳥全速配-票.xlsx", dataDate);
                    }
                    else if (company == "圓通自取")
                    {
                        fileName = string.Format("{0}-菜鳥圓通-票.xlsx", dataDate);
                    }
                    break;
                case "2":
                    if (company == "新竹物流")
                    {
                        fileName = string.Format("{0}-下午菜鳥新竹-票.xlsx", dataDate);
                    }
                    else if (company == "新瑞宅配")
                    {
                        fileName = string.Format("{0}-下午菜鳥全速配-票.xlsx", dataDate);
                    }
                    else if (company == "圓通自取")
                    {
                        fileName = string.Format("{0}-下午菜鳥圓通-票.xlsx", dataDate);
                    }
                    break;
                case "3":
                    if (company == "新竹物流")
                    {
                        fileName = string.Format("{0}-菜鳥當配-票.xlsx", dataDate);
                    }
                    else if (company == "圓通自取")
                    {
                        fileName = string.Format("{0}-菜鳥圓通-票.xlsx", dataDate);
                    }
                    break;
            }

            return fileName;
        }

        /// <summary>
        /// 特殊客戶（收客匯款）的檔名；時段沒有對應的檔案時回傳空字串。
        /// </summary>
        /// <param name="dataDate">資料日期（yyyyMMdd）。</param>
        /// <param name="timeBetween">時段。</param>
        /// <returns>檔名，「票」前面由呼叫端補上筆數。</returns>
        public string GetEtlSpecialFileName(string dataDate, string timeBetween)
        {
            var fileName = string.Empty;
            switch (timeBetween)
            {
                case "1":
                    fileName = string.Format("{0}-菜鳥-特殊客戶(收客匯款)-票.xlsx", dataDate);
                    break;
                case "2":
                    fileName = string.Format("{0}-下午菜鳥-特殊客戶(收客匯款)-票.xlsx", dataDate);
                    break;
                case "3":
                    fileName = string.Format("{0}-菜鳥當配-特殊客戶(收客匯款)-票.xlsx", dataDate);
                    break;
            }

            return fileName;
        }
    }
}
