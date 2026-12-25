using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using System.Data;

namespace Service.Services
{
    /// <summary>G 類稅金與海快稅金的調整明細表。</summary>
    public partial class DownloadService
    {
        /// <summary>
        /// 3-5.G類稅金調整明細表-Excel-報表
        /// </summary>
        /// <param name="dt"></param>
        /// <returns></returns>
        public IWorkbook GetSeaModifyGWorkbook(DataTable dt)
        {
            int tax1, tax2, ccfee, cod, fee, to_dlv_cod;
            string remark;
            IWorkbook workbook = new XSSFWorkbook();
            ISheet sheet = workbook.CreateSheet("報表");
            //表頭  
            IRow row = sheet.CreateRow(0);
            row.CreateCell(0).SetCellValue("項次");
            row.CreateCell(1).SetCellValue("狀態");
            row.CreateCell(2).SetCellValue("調整日");
            row.CreateCell(3).SetCellValue("作業日期");
            row.CreateCell(4).SetCellValue("倉儲");
            row.CreateCell(5).SetCellValue("客戶");
            row.CreateCell(6).SetCellValue("清關袋號");
            row.CreateCell(7).SetCellValue("運單號");
            row.CreateCell(8).SetCellValue("稅金1");
            row.CreateCell(9).SetCellValue("稅金2");
            row.CreateCell(10).SetCellValue("報關費");
            row.CreateCell(11).SetCellValue("到付款");
            row.CreateCell(12).SetCellValue("手續費");
            row.CreateCell(13).SetCellValue("代收貨款金額");
            row.CreateCell(14).SetCellValue("納稅義務人");
            row.CreateCell(15).SetCellValue("電話");
            row.CreateCell(16).SetCellValue("備註");
            row.CreateCell(17).SetCellValue("派件公司");
            row.CreateCell(18).SetCellValue("稅金類別");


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
            sheet.SetColumnWidth(12, 6000);
            sheet.SetColumnWidth(13, 6000);
            sheet.SetColumnWidth(14, 6000);
            sheet.SetColumnWidth(15, 6000);
            sheet.SetColumnWidth(16, 6000);
            sheet.SetColumnWidth(17, 6000);
            sheet.SetColumnWidth(18, 6000);

            for (int i = 0; i < dt.Rows.Count; i++)
            {

                tax1 = 0;
                tax2 = 0;
                ccfee = 0;
                cod = 0;
                fee = 0;
                to_dlv_cod = 0;

                int.TryParse(dt.Rows[i]["TAX1"].ToString(), out tax1);
                int.TryParse(dt.Rows[i]["TAX2"].ToString(), out tax2);
                int.TryParse(dt.Rows[i]["CCFEE"].ToString(), out ccfee);
                int.TryParse(dt.Rows[i]["COD"].ToString(), out cod);
                int.TryParse(dt.Rows[i]["FEE"].ToString(), out fee);
                int.TryParse(dt.Rows[i]["TO_DLV_COD"].ToString(), out to_dlv_cod);

                row = sheet.CreateRow(i + 1);
                row.CreateCell(0).SetCellValue(i + 1);
                row.CreateCell(1).SetCellValue(dt.Rows[i]["MEMO"].ToString());
                row.CreateCell(2).SetCellValue(dt.Rows[i]["MODIFY_DATADATE"].ToString());
                row.CreateCell(3).SetCellValue(dt.Rows[i]["DATADATE"].ToString());
                row.CreateCell(4).SetCellValue(dt.Rows[i]["SOURCE"].ToString());
                row.CreateCell(5).SetCellValue(dt.Rows[i]["CUST_NAME"].ToString());
                row.CreateCell(6).SetCellValue(dt.Rows[i]["TRACKINGNO"].ToString());
                row.CreateCell(7).SetCellValue(dt.Rows[i]["DLV_INV"].ToString());
                row.CreateCell(8).SetCellValue(tax1);
                row.CreateCell(9).SetCellValue(tax2);
                row.CreateCell(10).SetCellValue(ccfee);
                row.CreateCell(11).SetCellValue(cod);
                row.CreateCell(12).SetCellValue(fee);
                row.CreateCell(13).SetCellValue(to_dlv_cod);
                row.CreateCell(14).SetCellValue(dt.Rows[i]["RECIPIENT"].ToString());
                row.CreateCell(15).SetCellValue(dt.Rows[i]["RECPHONE"].ToString());
                remark = "單";
                if (dt.Rows[i]["COMBINE"].ToString() == "Y")
                {
                    remark = "併單";
                }
                else if (dt.Rows[i]["TYPE"].ToString() == "G")
                {
                    remark = "G類";
                }
                row.CreateCell(16).SetCellValue(remark);
                row.CreateCell(17).SetCellValue(dt.Rows[i]["DLV_COM"].ToString());
                row.CreateCell(18).SetCellValue(_globalService.GetTaxType(dt.Rows[i]["INCLUDE_TAX"].ToString()));
            }

            return workbook;
        }

        /// <summary>
        ///  3-6.海快TPCT及TIPC稅金調整明細表-Excel-報表
        /// </summary>
        /// <param name="dt"></param>
        /// <returns></returns>
        public IWorkbook GetSeaModifyWorkbook(DataTable dt)
        {
            int tax_Amount;
            IWorkbook workbook = new XSSFWorkbook();
            ISheet sheet = workbook.CreateSheet("報表");
            //表頭  
            IRow row = sheet.CreateRow(0);
            row.CreateCell(0).SetCellValue("項次");
            row.CreateCell(1).SetCellValue("調整日");
            row.CreateCell(2).SetCellValue("倉儲");
            row.CreateCell(3).SetCellValue("主提單號");
            row.CreateCell(4).SetCellValue("清關袋號");
            row.CreateCell(5).SetCellValue("併袋號");
            row.CreateCell(6).SetCellValue("稅單號碼");
            row.CreateCell(7).SetCellValue("運單號");
            row.CreateCell(8).SetCellValue("稅金");

            sheet.SetColumnWidth(0, 3000);
            sheet.SetColumnWidth(1, 6000);
            sheet.SetColumnWidth(2, 6000);
            sheet.SetColumnWidth(3, 6000);
            sheet.SetColumnWidth(4, 6000);
            sheet.SetColumnWidth(5, 6000);
            sheet.SetColumnWidth(6, 6000);
            sheet.SetColumnWidth(7, 6000);
            sheet.SetColumnWidth(8, 6000);

            for (int i = 0; i < dt.Rows.Count; i++)
            {
                tax_Amount = 0;
                int.TryParse(dt.Rows[i]["TAX_AMOUNT"].ToString(), out tax_Amount);

                row = sheet.CreateRow(i + 1);
                row.CreateCell(0).SetCellValue(i + 1);
                row.CreateCell(1).SetCellValue(dt.Rows[i]["MODIFY_DATADATE"].ToString());
                row.CreateCell(2).SetCellValue(dt.Rows[i]["DATA_TYPE"].ToString());
                row.CreateCell(3).SetCellValue(dt.Rows[i]["MAIN_NUMBER"].ToString());
                row.CreateCell(4).SetCellValue(dt.Rows[i]["BAG_NUMBER"].ToString());
                row.CreateCell(5).SetCellValue(dt.Rows[i]["MERGE_NUMBER"].ToString());
                row.CreateCell(6).SetCellValue(dt.Rows[i]["TAX_NUMBER"].ToString());
                row.CreateCell(7).SetCellValue(dt.Rows[i]["JETF_SERIAL"].ToString());
                row.CreateCell(8).SetCellValue(tax_Amount);

            }
            return workbook;
        }
    }
}
