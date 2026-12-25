using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using Service.Extensions;
using System.Data;

namespace Service.Services
{
    /// <summary>菜鳥包稅稅金方式修改報表。</summary>
    public partial class UploadService
    {
        /// <summary>
        /// 3-7.菜鳥包稅稅金方式修改上傳Workbook
        /// </summary>
        /// <param name="upload_time"></param>
        /// <param name="upload_ope"></param>
        /// <returns></returns>
        public IWorkbook GetCainiaoTaxEditWorkbook(string source, string column, string upload_time, string upload_ope)
        {
            IWorkbook workbook = new XSSFWorkbook();
            //取得菜鳥包稅稅金方式修改資料
            DataTable dt_Report = GetCainiaoTaxEdit(source, column, upload_time, upload_ope).dt;
            //產生EXCEL
            GetCainiaoTaxEditSheet(workbook, dt_Report, "菜鳥包稅稅金方式修改");
            return workbook;
        }

        /// <summary>
        /// 3-7.菜鳥包稅稅金方式修改上傳Sheet
        /// </summary>
        /// <param name="workbook"></param>
        /// <param name="dt_Report"></param>
        /// <param name="sheetName"></param>
        void GetCainiaoTaxEditSheet(IWorkbook workbook, DataTable dt_Report, string sheetName)
        {
            //取得EXCEL格式
            var cs_Center = NpoiStyle.CreateCenterWrapStyle(workbook);

            ISheet sheet = workbook.CreateSheet(sheetName);
            //表頭 
            IRow row = sheet.CreateRow(0);
            row.CreateCell(0).SetCellValue("分提單號");
            row.CreateCell(1).SetCellValue("稅金支付方式");
            row.CreateCell(2).SetCellValue("派件公司");

            row.GetCell(0).CellStyle = cs_Center;
            row.GetCell(1).CellStyle = cs_Center;
            row.GetCell(2).CellStyle = cs_Center;

            sheet.SetColumnWidth(0, 5000);
            sheet.SetColumnWidth(1, 5000);
            sheet.SetColumnWidth(2, 5000);
          
            for (int i = 0; i < dt_Report.Rows.Count; i++)
            {
                row = sheet.CreateRow(i + 1);
                row.CreateCell(0).SetCellValue(dt_Report.Rows[i]["TrackingNo"].ToString());
                row.CreateCell(1).SetCellValue(dt_Report.Rows[i]["TAX_PAYMENT"].ToString());
                row.CreateCell(2).SetCellValue(dt_Report.Rows[i]["TRANS_TAXPAYMENT"].ToString());
            }
        }
    }
}
