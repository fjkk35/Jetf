using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using Service.Extensions;
using Service.Models;
using System.Collections.Generic;
using System.Data;

namespace Service.Services
{
    /// <summary>蝦皮預約入倉明細表與處置說明報表。</summary>
    public partial class CargoService
    {
        /// <summary>
        /// 批量貨況查詢蝦皮明細表Workbook
        /// </summary>
        /// <param name="upload_time"></param>
        /// <param name="upload_ope"></param>
        /// <returns></returns>
        public IWorkbook GetBatchSearchCargoShopeeWorkbook(string upload_time, string upload_ope)
        {
            IWorkbook workbook = new XSSFWorkbook();
            //取得批量貨況查詢明細表
            DataTable dt_Report = GetBatchSearchCargo2(upload_time, upload_ope).dt;
            //產生EXCEL
            GetBatchSearchCargoShopeeSheet(workbook, dt_Report, "Details");
            return workbook;
        }

        /// <summary>
        /// 批量貨況查詢蝦皮明細表Sheet
        /// </summary>
        /// <param name="workbook"></param>
        /// <param name="dt_Report"></param>
        /// <param name="sheetName"></param>
        void GetBatchSearchCargoShopeeSheet(IWorkbook workbook, DataTable dt_Report, string sheetName)
        {
            //取得EXCEL格式
            var cs_Center = NpoiStyle.CreateCenterWrapStyle(workbook);

            ISheet sheet = workbook.CreateSheet(sheetName);
            //表頭 
            IRow row = sheet.CreateRow(0);
            row.CreateCell(0).SetCellValue("Region");
            row.CreateCell(1).SetCellValue("shopee_batch");
            //尾程單號
            row.CreateCell(2).SetCellValue("lm_tracking_no");
            //分提單號
            row.CreateCell(3).SetCellValue("ordersn");
            //客戶訂單號
            row.CreateCell(4).SetCellValue("sls_trace_no");
            row.CreateCell(5).SetCellValue("Return_type");
            row.CreateCell(6).SetCellValue("Cargo_ready_date");
            row.CreateCell(7).SetCellValue("return_sls_trace_no");
            row.CreateCell(8).SetCellValue("Return_lm_tracking_no");
            row.CreateCell(9).SetCellValue("Carton_number");
            row.CreateCell(10).SetCellValue("Width_cm");
            row.CreateCell(11).SetCellValue("Length_cm");
            row.CreateCell(12).SetCellValue("Height_cm");
            row.CreateCell(13).SetCellValue("cbm");
            row.CreateCell(14).SetCellValue("weight");

            row.GetCell(0).CellStyle = cs_Center;
            row.GetCell(1).CellStyle = cs_Center;
            row.GetCell(2).CellStyle = cs_Center;
            row.GetCell(3).CellStyle = cs_Center;
            row.GetCell(4).CellStyle = cs_Center;
            row.GetCell(5).CellStyle = cs_Center;
            row.GetCell(6).CellStyle = cs_Center;
            row.GetCell(7).CellStyle = cs_Center;
            row.GetCell(8).CellStyle = cs_Center;
            row.GetCell(9).CellStyle = cs_Center;
            row.GetCell(10).CellStyle = cs_Center;
            row.GetCell(11).CellStyle = cs_Center;
            row.GetCell(12).CellStyle = cs_Center;
            row.GetCell(13).CellStyle = cs_Center;
            row.GetCell(14).CellStyle = cs_Center;

            sheet.SetColumnWidth(0, 5000);
            sheet.SetColumnWidth(1, 5000);
            sheet.SetColumnWidth(2, 5000);
            sheet.SetColumnWidth(3, 5000);
            sheet.SetColumnWidth(4, 5000);
            sheet.SetColumnWidth(5, 5000);
            sheet.SetColumnWidth(6, 5000);
            sheet.SetColumnWidth(7, 6000);
            sheet.SetColumnWidth(8, 6000);
            sheet.SetColumnWidth(9, 5000);
            sheet.SetColumnWidth(10, 5000);
            sheet.SetColumnWidth(11, 5000);
            sheet.SetColumnWidth(12, 5000);
            sheet.SetColumnWidth(13, 5000);
            sheet.SetColumnWidth(14, 5000);

            string expressNo;
            for (int i = 0; i < dt_Report.Rows.Count; i++)
            {
                row = sheet.CreateRow(i + 1);
                expressNo = dt_Report.Rows[i]["EXPRESS_NO"].ToString().Trim();

                row.CreateCell(0).SetCellValue("TW");
                row.CreateCell(2).SetCellValue(expressNo != "" ? expressNo : "-");
                row.CreateCell(3).SetCellValue(dt_Report.Rows[i]["TrackingNo"].ToString());
                row.CreateCell(4).SetCellValue(dt_Report.Rows[i]["ORDER_NO"].ToString());
                row.CreateCell(5).SetCellValue("FD");
                row.CreateCell(7).SetCellValue("-");
                row.CreateCell(8).SetCellValue("-");
                row.CreateCell(9).SetCellValue("-");
                row.CreateCell(10).SetCellValue("-");
                row.CreateCell(11).SetCellValue("-");
                row.CreateCell(12).SetCellValue("-");
                row.CreateCell(13).SetCellValue("-");
                row.CreateCell(14).SetCellValue("-");
            }
        }

        /// <summary>
        /// 處置說明 Excel格式
        /// </summary>
        /// <param name="rows">處置說明報表資料列。</param>
        /// <returns>包含處置說明工作表的 Excel 活頁簿。</returns>
        public IWorkbook GetProcessWorkbook(IList<ProcessReportRowModel> rows)
        {
            IWorkbook workbook = new XSSFWorkbook();

            //取得EXCEL格式
            var cs_Center = NpoiStyle.CreateCenterWrapStyle(workbook);
            var dateStyle = NpoiStyle.CreateFormatStyle(workbook, "yyyy/mm/dd hh:mm:ss");
            var date2Style = NpoiStyle.CreateFormatStyle(workbook, "yyyy/mm/dd");

            XSSFDataFormat format = (XSSFDataFormat)workbook.CreateDataFormat();

            ISheet sheet = workbook.CreateSheet("報表");
            //表頭  
            IRow row = sheet.CreateRow(0);
            row.CreateCell(0).SetCellValue("輸入日期");
            row.CreateCell(1).SetCellValue("倉儲");
            row.CreateCell(2).SetCellValue("客戶名稱");
            row.CreateCell(3).SetCellValue("到港日");
            row.CreateCell(4).SetCellValue("主提單號");
            row.CreateCell(5).SetCellValue("清關袋號");
            row.CreateCell(6).SetCellValue("物流貨號");
            row.CreateCell(7).SetCellValue("入倉日期");
            row.CreateCell(8).SetCellValue("出倉日期");
            row.CreateCell(9).SetCellValue("收件人名稱");
            row.CreateCell(10).SetCellValue("收件人電話");
            row.CreateCell(11).SetCellValue("處置說明");
            row.CreateCell(12).SetCellValue("輸入時間");
            row.CreateCell(13).SetCellValue("輸入人員姓名");
            row.CreateCell(14).SetCellValue("處置說明結案碼");
            row.CreateCell(15).SetCellValue("輸入結案碼時間");
            row.CreateCell(16).SetCellValue("輸入結案碼人員姓名");


            sheet.SetColumnWidth(0, 3000);
            sheet.SetColumnWidth(1, 3000);
            sheet.SetColumnWidth(2, 8000);
            sheet.SetColumnWidth(3, 4000);
            sheet.SetColumnWidth(4, 6000);
            sheet.SetColumnWidth(5, 6000);
            sheet.SetColumnWidth(6, 6000);
            sheet.SetColumnWidth(7, 6000);
            sheet.SetColumnWidth(8, 6000);
            sheet.SetColumnWidth(9, 8000);
            sheet.SetColumnWidth(10, 6000);
            sheet.SetColumnWidth(11, 30000);
            sheet.SetColumnWidth(12, 6000);
            sheet.SetColumnWidth(13, 6000);
            sheet.SetColumnWidth(14, 6000);
            sheet.SetColumnWidth(15, 6000);
            sheet.SetColumnWidth(16, 6000);


            for (int i = 0; i < rows.Count; i++)
            {
                row = sheet.CreateRow(i + 1);

                var item = rows[i];
                row.CreateCell(0).SetCellValue(item.DataDate ?? "");
                row.CreateCell(1).SetCellValue(item.IDataType ?? "");
                row.CreateCell(2).SetCellValue(item.Customer ?? "");
                if (item.Eta.HasValue)
                {
                    row.CreateCell(3).SetCellValue(item.Eta.Value);
                    row.GetCell(3).CellStyle = date2Style;
                }
                else
                {
                    row.CreateCell(3).SetCellValue("");
                }

                row.CreateCell(4).SetCellValue(item.MainNumber ?? "");
                row.CreateCell(5).SetCellValue(item.BlNo ?? "");
                row.CreateCell(6).SetCellValue(item.DlvInv ?? "");
                if (item.ISignInTime.HasValue)
                {
                    row.CreateCell(7).SetCellValue(item.ISignInTime.Value);
                    row.GetCell(7).CellStyle = dateStyle;
                }
                if (item.ISignOutTime.HasValue)
                {
                    row.CreateCell(8).SetCellValue(item.ISignOutTime.Value);
                    row.GetCell(8).CellStyle = dateStyle;
                }
                row.CreateCell(9).SetCellValue(item.Importer ?? "");
                row.CreateCell(10).SetCellValue(item.ImPhoneNo ?? "");
                row.CreateCell(11).SetCellValue(item.Remark ?? "");
                if (item.CreateDateTime.HasValue)
                {
                    row.CreateCell(12).SetCellValue(item.CreateDateTime.Value);
                    row.GetCell(12).CellStyle = dateStyle;
                }
                row.CreateCell(13).SetCellValue(item.UserName ?? "");
                row.CreateCell(14).SetCellValue(item.Finish ?? "");
                if (item.FinishDateTime.HasValue)
                {
                    row.CreateCell(15).SetCellValue(item.FinishDateTime.Value);
                    row.GetCell(15).CellStyle = dateStyle;
                }
                row.CreateCell(16).SetCellValue(item.FinishUserName ?? "");
            }

            return workbook;
        }
    }
}
