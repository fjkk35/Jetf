using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using Service.Extensions;
using System.Data;

namespace Service.Services
{
    /// <summary>開立電子發票作業報表。</summary>
    public partial class InvoiceService
    {
        /// <summary>
        /// 批量貨況查詢明細表Workbook
        /// </summary>
        /// <param name="upload_time"></param>
        /// <param name="upload_ope"></param>
        /// <returns></returns>
        public IWorkbook GetInvoiceWorkWorkbook(string upload_time, string upload_ope)
        {
            IWorkbook workbook = new XSSFWorkbook();
            //取得空快錯單袋號資料
            DataTable dt = GetInvoiceWork(upload_time, upload_ope).dt;
            //產生EXCEL
            GetInvoiceWorkSheet(workbook, dt, "開立電子發票作業");
            return workbook;
        }

        /// <summary>
        /// 開立電子發票作業Sheet
        /// </summary>
        /// <param name="workbook"></param>
        /// <param name="dt_Report"></param>
        /// <param name="sheetName"></param>
        void GetInvoiceWorkSheet(IWorkbook workbook, DataTable dt, string sheetName)
        {
            //取得EXCEL格式
            var cs_Center = NpoiStyle.CreateCenterWrapStyle(workbook);

            ISheet sheet = workbook.CreateSheet(sheetName);
            //表頭 
            IRow row = sheet.CreateRow(0);
            row.CreateCell(0).SetCellValue("序號");
            row.CreateCell(1).SetCellValue("資料代號");
            row.CreateCell(2).SetCellValue("發票號碼");
            row.CreateCell(3).SetCellValue("發票日期");
            row.CreateCell(4).SetCellValue("發票時間");
            row.CreateCell(5).SetCellValue("應稅發票總銷售額(不含稅金額)");
            row.CreateCell(6).SetCellValue("免稅發票總銷售額");
            row.CreateCell(7).SetCellValue("零稅率發票總銷售額");
            row.CreateCell(8).SetCellValue("發票總稅額");
            row.CreateCell(9).SetCellValue("發票總金額(含稅)");
            row.CreateCell(10).SetCellValue("統一編號");
            row.CreateCell(11).SetCellValue("統編抬頭");
            row.CreateCell(12).SetCellValue("發票開立通知方式");
            row.CreateCell(13).SetCellValue("收件人Email");
            row.CreateCell(14).SetCellValue("收件人手機");
            row.CreateCell(15).SetCellValue("銷售單交易識別碼");
            row.CreateCell(16).SetCellValue("銷售單交易編號");
            row.CreateCell(17).SetCellValue("銷售單交易日期");
            row.CreateCell(18).SetCellValue("銷售單交易時間");
            row.CreateCell(19).SetCellValue("個人/公司識別碼");
            row.CreateCell(20).SetCellValue("會員登入帳號");
            row.CreateCell(21).SetCellValue("發票第一聯說明文字");
            row.CreateCell(22).SetCellValue("發票備註");
            row.CreateCell(23).SetCellValue("通關方式註記");
            row.CreateCell(24).SetCellValue("買受人註記欄");
            row.CreateCell(25).SetCellValue("買受人簽署適用零稅率註記");
            row.CreateCell(26).SetCellValue("發票收件地址-郵遞區號");
            row.CreateCell(27).SetCellValue("發票收件地址-街道路名");
            row.CreateCell(28).SetCellValue("銷售項目序號");
            row.CreateCell(29).SetCellValue("銷售品名");
            row.CreateCell(30).SetCellValue("銷售數量");
            row.CreateCell(31).SetCellValue("未稅單價");
            row.CreateCell(32).SetCellValue("品項未稅銷售額");
            row.CreateCell(33).SetCellValue("銷稅稅別");
            row.CreateCell(34).SetCellValue("產品描述");
            row.CreateCell(35).SetCellValue("單位");
            row.CreateCell(36).SetCellValue("單一欄位備註");
            row.CreateCell(37).SetCellValue("相關號碼");
            row.CreateCell(38).SetCellValue("沖帳別");
            row.CreateCell(39).SetCellValue("相關號碼");
            row.CreateCell(40).SetCellValue("彙開註記");
            row.CreateCell(41).SetCellValue("扣抵金額");
            row.CreateCell(42).SetCellValue("原幣金額");
            row.CreateCell(43).SetCellValue("匯率");
            row.CreateCell(44).SetCellValue("幣別");
            row.CreateCell(45).SetCellValue("發票列印方式");
            row.CreateCell(46).SetCellValue("發票收件人");

            for (int i = 0; i < 47; i++)
            {
                row.GetCell(i).CellStyle = cs_Center;
                sheet.AutoSizeColumn(i);
            }

            sheet.SetColumnWidth(2,6000);

            int irow = 1;
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                row = sheet.CreateRow(irow);
                row.CreateCell(0).SetCellValue(dt.Rows[i]["Seq"].ToString());
                row.CreateCell(1).SetCellValue("M");
                row.CreateCell(2).SetCellValue(dt.Rows[i]["InvoiceNo"].ToString());
                row.CreateCell(3).SetCellValue(dt.Rows[i]["InvoiceDate"].ToString());
                row.CreateCell(5).SetCellValue(dt.Rows[i]["Amount"].ToString());
                row.CreateCell(6).SetCellValue("0");
                row.CreateCell(7).SetCellValue("0");
                row.CreateCell(8).SetCellValue(dt.Rows[i]["Tax"].ToString());
                row.CreateCell(9).SetCellValue(dt.Rows[i]["TotalAmount"].ToString());
                row.CreateCell(10).SetCellValue(dt.Rows[i]["VATNo"].ToString());
                row.CreateCell(11).SetCellValue(dt.Rows[i]["VATTitle"].ToString());
                row.CreateCell(12).SetCellValue("0");
                row.CreateCell(13).SetCellValue(dt.Rows[i]["Email"].ToString());
                row.CreateCell(45).SetCellValue("4");
                irow++;

                row = sheet.CreateRow(irow);
                row.CreateCell(0).SetCellValue(dt.Rows[i]["Seq"].ToString());
                row.CreateCell(1).SetCellValue("D");
                row.CreateCell(28).SetCellValue("0001");
                row.CreateCell(29).SetCellValue(dt.Rows[i]["ProductName"].ToString());
                row.CreateCell(30).SetCellValue("1");
                row.CreateCell(31).SetCellValue(dt.Rows[i]["Amount"].ToString());
                row.CreateCell(32).SetCellValue(dt.Rows[i]["Amount"].ToString());
                row.CreateCell(33).SetCellValue("T");
                row.CreateCell(36).SetCellValue(dt.Rows[i]["TrackingNo"].ToString());
                irow++;
            }
        }
    }
}
