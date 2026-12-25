using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using System.Data;

namespace Service.Services.WorkLoad
{
    /// <summary>空快錯單袋號報表。</summary>
    public partial class WorkLoadService
    {
        /// <summary>
        /// 上傳空快錯單-上傳檔案-下載Excel-Workbook
        /// </summary>
        /// <param name="upload_time"></param>
        /// <param name="upload_ope"></param>
        /// <returns></returns>
        public IWorkbook GetEtlBagNoWorkbook(string upload_time, string upload_ope)
        {
            IWorkbook workbook = new XSSFWorkbook();
            //取得空快錯單袋號資料
            DataTable dt_Report = GetEtlBagNo(upload_time, upload_ope).dt;
            //產生EXCEL
            GetEtlBagNoSheet(workbook, dt_Report, "空快錯單袋號");
            return workbook;
        }

        /// <summary>
        /// 上傳空快錯單-上傳檔案-下載Excel-Workbook-頁籤-空快錯單袋號
        /// </summary>
        /// <param name="workbook"></param>
        /// <param name="dt_Report"></param>
        /// <param name="sheetName"></param>
        void GetEtlBagNoSheet(IWorkbook workbook, DataTable dt_Report, string sheetName)
        {
            //取得EXCEL格式
            GetWorkbookStyle(workbook);

            ISheet sheet = workbook.CreateSheet(sheetName);
            //表頭 
            IRow row = sheet.CreateRow(0);
            row.CreateCell(0).SetCellValue("袋號");
            row.CreateCell(1).SetCellValue("主號");
            row.CreateCell(2).SetCellValue("分提單號");

            row.GetCell(0).CellStyle = cs_Center;
            row.GetCell(1).CellStyle = cs_Center;
            row.GetCell(2).CellStyle = cs_Center;

            sheet.SetColumnWidth(0, 5000);
            sheet.SetColumnWidth(1, 5000);
            sheet.SetColumnWidth(2, 5000);

            for (int i = 0; i < dt_Report.Rows.Count; i++)
            {
                row = sheet.CreateRow(i + 1);
                row.CreateCell(0).SetCellValue(dt_Report.Rows[i]["BAGNO"].ToString());
                row.CreateCell(1).SetCellValue(dt_Report.Rows[i]["MAINNUMBER"].ToString());
                row.CreateCell(2).SetCellValue(dt_Report.Rows[i]["TRACKINGNO"].ToString());
            }
        }
    }
}
