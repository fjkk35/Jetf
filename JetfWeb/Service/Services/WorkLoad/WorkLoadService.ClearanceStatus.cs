using NPOI.SS.UserModel;
using NPOI.SS.Util;
using NPOI.XSSF.UserModel;
using System;
using System.Data;
using System.Linq;

namespace Service.Services.WorkLoad
{
    /// <summary>海快、空快通關狀態彙總表。</summary>
    public partial class WorkLoadService
    {
        /// <summary>
        /// 海快通關狀態彙總表-Excel-海快
        /// </summary>
        /// <param name="original"></param>
        /// <param name="sDate"></param>
        /// <param name="eDate"></param>
        /// <returns></returns>
        public IWorkbook GetCCStatusSetReportWorkbook(string original, string sDate, string eDate)
        {
            IWorkbook workbook = new XSSFWorkbook();
            //總表
            DataTable dt_Report = _incomeService.IncomeDetailsReport(original, sDate, eDate).dt;
            //海快通關狀態彙總表
            GetCCStatusSetReportSheet(workbook, dt_Report, "海快通關狀態彙總表", sDate, eDate);

            return workbook;
        }

        /// <summary>
        /// 海快通關狀態彙總表-Excel-海快-頁籤-海快通關狀態彙總表
        /// </summary>
        /// <param name="workbook"></param>
        /// <param name="sDate"></param>
        /// <param name="eDate"></param>
        void GetCCStatusSetReportSheet(IWorkbook workbook, DataTable dt_Report, string sheetName, string sDate, string eDate)
        {
            int rowCount, total_fee, total_bag_number, total_count, total_piece, total_out_piece, total_piece_all, total_piece_c3, total_tax_N, total_tax_Y, total_tax_C, total_ccfee;
            double total_cc, total_gw, total_gw_all, total_tariff;

            //取得EXCEL格式
            GetWorkbookStyle(workbook);

            ISheet sheet = workbook.CreateSheet(sheetName);
            //合併儲存格
            IRow row = sheet.CreateRow(0);
            sheet.AddMergedRegion(new CellRangeAddress(0, 1, 0, 10));
            row.CreateCell(0).SetCellValue(sDate + "-" + eDate + sheetName);
            row.GetCell(0).CellStyle = cs_Title_Left;
            //表頭 
            row = sheet.CreateRow(2);
            row.CreateCell(0).SetCellValue("入倉日");
            row.CreateCell(1).SetCellValue("倉儲");
            row.CreateCell(2).SetCellValue("通關主號數");
            row.CreateCell(3).SetCellValue("入倉件數\nA");
            row.CreateCell(4).SetCellValue("出倉件數\nB");
            row.CreateCell(5).SetCellValue("C3件數\nC");
            row.CreateCell(6).SetCellValue("留庫件數\nD=A-B");
            row.CreateCell(7).SetCellValue("查驗比率\n(C+D)/A");
            row.CreateCell(8).SetCellValue("入倉毛重");
            row.CreateCell(9).SetCellValue("袋數");
            row.CreateCell(10).SetCellValue("筆數");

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

            sheet.SetColumnWidth(0, 3500);
            sheet.SetColumnWidth(1, 3500);
            sheet.SetColumnWidth(2, 5000);
            sheet.SetColumnWidth(3, 3500);
            sheet.SetColumnWidth(4, 3500);
            sheet.SetColumnWidth(3, 4500);
            sheet.SetColumnWidth(4, 4500);
            sheet.SetColumnWidth(5, 4500);
            sheet.SetColumnWidth(6, 4500);
            sheet.SetColumnWidth(7, 4500);
            sheet.SetColumnWidth(8, 4500);
            sheet.SetColumnWidth(9, 4500);
            sheet.SetColumnWidth(10, 4500);


            var dt_Group_Type = from t in dt_Report.AsEnumerable()
                                group t by new { DATADATE = t.Field<string>("DATADATE"), I_DATA_TYPE = t.Field<string>("I_DATA_TYPE") } into g
                                orderby g.Key.DATADATE
                                select new
                                {
                                    DATADATE = g.Key.DATADATE,
                                    I_DATA_TYPE = g.Key.I_DATA_TYPE,
                                    TOTAL_MAINNUMBER = g.Count(),
                                    TOTAL_PIECE = g.Sum(r => r.Field<int?>("TOTAL_PIECE")),
                                    TOTAL_OUT_PIECE = g.Sum(r => r.Field<int?>("TOTAL_OUT_PIECE")),
                                    TOTAL_PIECE_C3 = g.Sum(r => r.Field<int?>("TOTAL_PIECE_C3")),
                                    TOTAL_GW = g.Sum(r => r.Field<decimal?>("TOTAL_GW")),
                                    TOTAL_BAG_NUMBER = g.Sum(r => r.Field<int?>("TOTAL_BAG_NUMBER")),
                                    TOTAL_COUNT = g.Sum(r => r.Field<int?>("TOTAL_COUNT")),
                                    TOTAL_CC = g.Sum(r => r.Field<decimal?>("TOTAL_CC")),
                                    TOTAL_FEE = g.Sum(r => r.Field<int?>("TOTAL_FEE")),
                                    TOTAL_TARIFF = g.Sum(r => r.Field<decimal?>("TOTAL_TARIFF")),
                                    TOTAL_TAX_Y = g.Sum(r => r.Field<int?>("TOTAL_TAX_Y")),
                                    TOTAL_TAX_C = g.Sum(r => r.Field<int?>("TOTAL_TAX_C")),
                                    TOTAL_TAX_N = g.Sum(r => r.Field<int?>("TOTAL_TAX_N")),
                                    TOTAL_CCFEE = g.Sum(r => r.Field<int?>("TOTAL_CCFEE")),
                                };

            var dt_Group_Day = from t in dt_Report.AsEnumerable()
                               group t by new { DATADATE = t.Field<string>("DATADATE") } into g
                               orderby g.Key.DATADATE
                               select new
                               {
                                   DATADATE = g.Key.DATADATE,
                                   I_DATA_TYPE = "日小計",
                                   TOTAL_MAINNUMBER = g.Count(),
                                   TOTAL_PIECE = g.Sum(r => r.Field<int?>("TOTAL_PIECE")),
                                   TOTAL_OUT_PIECE = g.Sum(r => r.Field<int?>("TOTAL_OUT_PIECE")),
                                   TOTAL_PIECE_C3 = g.Sum(r => r.Field<int?>("TOTAL_PIECE_C3")),
                                   TOTAL_GW = g.Sum(r => r.Field<decimal?>("TOTAL_GW")),
                                   TOTAL_BAG_NUMBER = g.Sum(r => r.Field<int?>("TOTAL_BAG_NUMBER")),
                                   TOTAL_COUNT = g.Sum(r => r.Field<int?>("TOTAL_COUNT")),
                                   TOTAL_CC = g.Sum(r => r.Field<decimal?>("TOTAL_CC")),
                                   TOTAL_FEE = g.Sum(r => r.Field<int?>("TOTAL_FEE")),
                                   TOTAL_TARIFF = g.Sum(r => r.Field<decimal?>("TOTAL_TARIFF")),
                                   TOTAL_TAX_Y = g.Sum(r => r.Field<int?>("TOTAL_TAX_Y")),
                                   TOTAL_TAX_C = g.Sum(r => r.Field<int?>("TOTAL_TAX_C")),
                                   TOTAL_TAX_N = g.Sum(r => r.Field<int?>("TOTAL_TAX_N")),
                                   TOTAL_CCFEE = g.Sum(r => r.Field<int?>("TOTAL_CCFEE")),
                               };

            //for (int i = 0; i < dr.Length; i++)
            rowCount = 3;
            foreach (var item in dt_Group_Day)
            {
                total_fee = 0;
                total_bag_number = 0;
                total_count = 0;
                total_tax_N = 0;
                total_tax_Y = 0;
                total_tax_C = 0;
                total_ccfee = 0;
                total_piece = 0;
                total_out_piece = 0;
                total_piece_all = 0;
                total_piece_c3 = 0;

                total_cc = 0;
                total_gw = 0;
                total_gw_all = 0;
                total_tariff = 0;

                int.TryParse(item.TOTAL_FEE.ToString(), out total_fee);
                int.TryParse(item.TOTAL_BAG_NUMBER.ToString(), out total_bag_number);
                int.TryParse(item.TOTAL_COUNT.ToString(), out total_count);
                int.TryParse(item.TOTAL_TAX_N.ToString(), out total_tax_N);
                int.TryParse(item.TOTAL_TAX_Y.ToString(), out total_tax_Y);
                int.TryParse(item.TOTAL_TAX_C.ToString(), out total_tax_C);
                int.TryParse(item.TOTAL_CCFEE.ToString(), out total_ccfee);
                int.TryParse(item.TOTAL_PIECE.ToString(), out total_piece);
                int.TryParse(item.TOTAL_OUT_PIECE.ToString(), out total_out_piece);
                //int.TryParse(item.TOTAL_GW_PIECE_All.ToString().Split(',')[1], out total_piece_all);
                int.TryParse(item.TOTAL_PIECE_C3.ToString(), out total_piece_c3);

                double.TryParse(item.TOTAL_CC.ToString(), out total_cc);
                double.TryParse(item.TOTAL_GW.ToString(), out total_gw);
                //double.TryParse(item.TOTAL_GW_PIECE_All.ToString().Split(',')[0], out total_gw_all);
                double.TryParse(item.TOTAL_TARIFF.ToString(), out total_tariff);

                row = sheet.CreateRow(rowCount);
                row.CreateCell(0).SetCellValue(item.DATADATE.ToString());
                row.CreateCell(1).SetCellValue(item.I_DATA_TYPE ?? "");
                row.CreateCell(2).SetCellValue(item.TOTAL_MAINNUMBER);
                row.CreateCell(3).SetCellValue(total_piece);
                row.CreateCell(4).SetCellValue(total_out_piece);
                row.CreateCell(5).SetCellValue(total_piece_c3);
                row.CreateCell(6).SetCellValue(total_piece - total_out_piece);
                row.CreateCell(7).CellFormula = $"(F{rowCount + 1}+G{rowCount + 1})/D{rowCount + 1}";
                row.CreateCell(8).SetCellValue(Math.Ceiling(total_gw));
                row.CreateCell(9).SetCellValue(total_bag_number);
                row.CreateCell(10).SetCellValue(total_count);

                row.GetCell(2).CellStyle = cs_Int;
                row.GetCell(3).CellStyle = cs_Int;
                row.GetCell(4).CellStyle = cs_Int;
                row.GetCell(5).CellStyle = cs_Int;
                row.GetCell(6).CellStyle = cs_Int;
                row.GetCell(7).CellStyle = cs_Percent2;
                row.GetCell(8).CellStyle = cs_Int;
                row.GetCell(9).CellStyle = cs_Int;
                row.GetCell(10).CellStyle = cs_Int;

                rowCount++;
            }

            foreach (var item in dt_Group_Type)
            {
                total_fee = 0;
                total_bag_number = 0;
                total_count = 0;
                total_tax_N = 0;
                total_tax_Y = 0;
                total_tax_C = 0;
                total_ccfee = 0;
                total_piece = 0;
                total_out_piece = 0;
                total_piece_all = 0;
                total_piece_c3 = 0;

                total_cc = 0;
                total_gw = 0;
                total_gw_all = 0;
                total_tariff = 0;

                int.TryParse(item.TOTAL_FEE.ToString(), out total_fee);
                int.TryParse(item.TOTAL_BAG_NUMBER.ToString(), out total_bag_number);
                int.TryParse(item.TOTAL_COUNT.ToString(), out total_count);
                int.TryParse(item.TOTAL_TAX_N.ToString(), out total_tax_N);
                int.TryParse(item.TOTAL_TAX_Y.ToString(), out total_tax_Y);
                int.TryParse(item.TOTAL_TAX_C.ToString(), out total_tax_C);
                int.TryParse(item.TOTAL_CCFEE.ToString(), out total_ccfee);
                int.TryParse(item.TOTAL_PIECE.ToString(), out total_piece);
                int.TryParse(item.TOTAL_OUT_PIECE.ToString(), out total_out_piece);
                //int.TryParse(item.TOTAL_GW_PIECE_All.ToString().Split(',')[1], out total_piece_all);
                int.TryParse(item.TOTAL_PIECE_C3.ToString(), out total_piece_c3);

                double.TryParse(item.TOTAL_CC.ToString(), out total_cc);
                double.TryParse(item.TOTAL_GW.ToString(), out total_gw);
                //double.TryParse(item.TOTAL_GW_PIECE_All.ToString().Split(',')[0], out total_gw_all);
                double.TryParse(item.TOTAL_TARIFF.ToString(), out total_tariff);

                row = sheet.CreateRow(rowCount);
                row.CreateCell(0).SetCellValue(item.DATADATE.ToString());
                row.CreateCell(1).SetCellValue(item.I_DATA_TYPE ?? "");
                row.CreateCell(2).SetCellValue(item.TOTAL_MAINNUMBER);
                row.CreateCell(3).SetCellValue(total_piece);
                row.CreateCell(4).SetCellValue(total_out_piece);
                row.CreateCell(5).SetCellValue(total_piece_c3);
                row.CreateCell(6).SetCellValue(total_piece - total_out_piece);
                row.CreateCell(7).CellFormula = $"(F{rowCount + 1}+G{rowCount + 1})/D{rowCount + 1}";
                row.CreateCell(8).SetCellValue(Math.Ceiling(total_gw));
                row.CreateCell(9).SetCellValue(total_bag_number);
                row.CreateCell(10).SetCellValue(total_count);

                row.GetCell(2).CellStyle = cs_Int;
                row.GetCell(3).CellStyle = cs_Int;
                row.GetCell(4).CellStyle = cs_Int;
                row.GetCell(5).CellStyle = cs_Int;
                row.GetCell(6).CellStyle = cs_Int;
                row.GetCell(7).CellStyle = cs_Percent2;
                row.GetCell(8).CellStyle = cs_Int;
                row.GetCell(9).CellStyle = cs_Int;
                row.GetCell(10).CellStyle = cs_Int;
                rowCount++;
            }
        }

        /// <summary>
        /// 海快通關狀態彙總表-Excel-Workbook
        /// </summary>
        /// <param name="original"></param>
        /// <param name="sDate"></param>
        /// <param name="eDate"></param>
        /// <returns></returns>
        public IWorkbook GetCCStatusEtlReportWorkbook(string original, string sDate, string eDate)
        {
            IWorkbook workbook = new XSSFWorkbook();
            //總表
            DataTable dt_Report = _incomeService.IncomeDetailsReport(original, sDate, eDate).dt;
            //空快通關狀態彙總表
            GetCCStatusEtlReportSheet(workbook, dt_Report, "空快通關狀態彙總表", sDate, eDate);
            return workbook;
        }

        /// <summary>
        /// 海快通關狀態彙總表-Excel-Workbook-頁籤-空快通關狀態彙總表
        /// </summary>
        /// <param name="workbook"></param>
        /// <param name="sDate"></param>
        /// <param name="eDate"></param>
        void GetCCStatusEtlReportSheet(IWorkbook workbook, DataTable dt_Report, string sheetName, string sDate, string eDate)
        {
            int rowCount, total_fee, total_bag_number, total_out_bag_number, total_count, total_piece, total_out_piece, total_piece_all, total_piece_c3, total_tax_N, total_tax_Y, total_tax_C, total_ccfee;
            double total_cc, total_gw, total_gw_all, total_tariff;

            //取得EXCEL格式
            GetWorkbookStyle(workbook);

            ISheet sheet = workbook.CreateSheet(sheetName);
            //合併儲存格
            IRow row = sheet.CreateRow(0);
            sheet.AddMergedRegion(new CellRangeAddress(0, 1, 0, 10));
            row.CreateCell(0).SetCellValue(sDate + "-" + eDate + sheetName);
            row.GetCell(0).CellStyle = cs_Title_Left;
            //表頭 
            row = sheet.CreateRow(2);
            row.CreateCell(0).SetCellValue("入倉日");
            row.CreateCell(1).SetCellValue("倉儲");
            row.CreateCell(2).SetCellValue("通關主號數");
            row.CreateCell(3).SetCellValue("入倉件數\nA");
            row.CreateCell(4).SetCellValue("出倉件數\nB");
            row.CreateCell(5).SetCellValue("入倉袋數\nC");
            row.CreateCell(6).SetCellValue("出倉袋數\nD");
            row.CreateCell(7).SetCellValue("查驗袋數\nE=C-D");
            row.CreateCell(8).SetCellValue("查驗比率\nE/A");
            row.CreateCell(9).SetCellValue("入倉毛重");
            row.CreateCell(10).SetCellValue("筆數");
            row.Height = 30 * 40;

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

            sheet.SetColumnWidth(0, 3500);
            sheet.SetColumnWidth(1, 3500);
            sheet.SetColumnWidth(2, 5000);
            sheet.SetColumnWidth(3, 3500);
            sheet.SetColumnWidth(4, 3500);
            sheet.SetColumnWidth(3, 4500);
            sheet.SetColumnWidth(4, 4500);
            sheet.SetColumnWidth(5, 4500);
            sheet.SetColumnWidth(6, 4500);
            sheet.SetColumnWidth(7, 4500);
            sheet.SetColumnWidth(8, 4500);
            sheet.SetColumnWidth(9, 4500);
            sheet.SetColumnWidth(10, 4500);

            var dt_Group_Type = from t in dt_Report.AsEnumerable()
                                group t by new { DATADATE = t.Field<string>("DATADATE"), I_DATA_TYPE = t.Field<string>("I_DATA_TYPE") } into g
                                orderby g.Key.DATADATE
                                select new
                                {
                                    DATADATE = g.Key.DATADATE,
                                    I_DATA_TYPE = g.Key.I_DATA_TYPE,
                                    TOTAL_MAINNUMBER = g.Count(),
                                    TOTAL_PIECE = g.Sum(r => r.Field<int?>("TOTAL_PIECE")),
                                    TOTAL_OUT_PIECE = g.Sum(r => r.Field<int?>("TOTAL_OUT_PIECE")),
                                    TOTAL_PIECE_C3 = g.Sum(r => r.Field<int?>("TOTAL_PIECE_C3")),
                                    TOTAL_GW = g.Sum(r => r.Field<decimal?>("TOTAL_GW")),
                                    TOTAL_BAG_NUMBER = g.Sum(r => r.Field<int?>("TOTAL_BAG_NUMBER")),
                                    TOTAL_OUT_BAG_NUMBER = g.Sum(r => r.Field<int?>("TOTAL_OUT_BAG_NUMBER")),
                                    TOTAL_COUNT = g.Sum(r => r.Field<int?>("TOTAL_COUNT")),
                                    TOTAL_CC = g.Sum(r => r.Field<int?>("TOTAL_CC")),
                                    TOTAL_FEE = g.Sum(r => r.Field<int?>("TOTAL_FEE")),
                                    TOTAL_TARIFF = g.Sum(r => r.Field<int?>("TOTAL_TARIFF")),
                                    TOTAL_TAX_Y = g.Sum(r => r.Field<int?>("TOTAL_TAX_Y")),
                                    TOTAL_TAX_C = g.Sum(r => r.Field<int?>("TOTAL_TAX_C")),
                                    TOTAL_TAX_N = g.Sum(r => r.Field<int?>("TOTAL_TAX_N")),
                                    TOTAL_CCFEE = g.Sum(r => r.Field<int?>("TOTAL_CCFEE")),
                                };

            var dt_Group_Day = from t in dt_Report.AsEnumerable()
                               group t by new { DATADATE = t.Field<string>("DATADATE") } into g
                               orderby g.Key.DATADATE
                               select new
                               {
                                   DATADATE = g.Key.DATADATE,
                                   I_DATA_TYPE = "日小計",
                                   TOTAL_MAINNUMBER = g.Count(),
                                   TOTAL_PIECE = g.Sum(r => r.Field<int?>("TOTAL_PIECE")),
                                   TOTAL_OUT_PIECE = g.Sum(r => r.Field<int?>("TOTAL_OUT_PIECE")),
                                   TOTAL_PIECE_C3 = g.Sum(r => r.Field<int?>("TOTAL_PIECE_C3")),
                                   TOTAL_GW = g.Sum(r => r.Field<decimal?>("TOTAL_GW")),
                                   TOTAL_BAG_NUMBER = g.Sum(r => r.Field<int?>("TOTAL_BAG_NUMBER")),
                                   TOTAL_OUT_BAG_NUMBER = g.Sum(r => r.Field<int?>("TOTAL_OUT_BAG_NUMBER")),
                                   TOTAL_COUNT = g.Sum(r => r.Field<int?>("TOTAL_COUNT")),
                                   TOTAL_CC = g.Sum(r => r.Field<int?>("TOTAL_CC")),
                                   TOTAL_FEE = g.Sum(r => r.Field<int?>("TOTAL_FEE")),
                                   TOTAL_TARIFF = g.Sum(r => r.Field<int?>("TOTAL_TARIFF")),
                                   TOTAL_TAX_Y = g.Sum(r => r.Field<int?>("TOTAL_TAX_Y")),
                                   TOTAL_TAX_C = g.Sum(r => r.Field<int?>("TOTAL_TAX_C")),
                                   TOTAL_TAX_N = g.Sum(r => r.Field<int?>("TOTAL_TAX_N")),
                                   TOTAL_CCFEE = g.Sum(r => r.Field<int?>("TOTAL_CCFEE")),
                               };

            //for (int i = 0; i < dr.Length; i++)
            rowCount = 3;
            foreach (var item in dt_Group_Day)
            {
                total_fee = 0;
                total_bag_number = 0;
                total_out_bag_number = 0;
                total_count = 0;
                total_tax_N = 0;
                total_tax_Y = 0;
                total_tax_C = 0;
                total_ccfee = 0;
                total_piece = 0;
                total_out_piece = 0;
                total_piece_all = 0;
                total_piece_c3 = 0;

                total_cc = 0;
                total_gw = 0;
                total_gw_all = 0;
                total_tariff = 0;

                int.TryParse(item.TOTAL_FEE.ToString(), out total_fee);
                int.TryParse(item.TOTAL_BAG_NUMBER.ToString(), out total_bag_number);
                int.TryParse(item.TOTAL_OUT_BAG_NUMBER.ToString(), out total_out_bag_number);
                int.TryParse(item.TOTAL_COUNT.ToString(), out total_count);
                int.TryParse(item.TOTAL_TAX_N.ToString(), out total_tax_N);
                int.TryParse(item.TOTAL_TAX_Y.ToString(), out total_tax_Y);
                int.TryParse(item.TOTAL_TAX_C.ToString(), out total_tax_C);
                int.TryParse(item.TOTAL_CCFEE.ToString(), out total_ccfee);
                int.TryParse(item.TOTAL_PIECE.ToString(), out total_piece);
                int.TryParse(item.TOTAL_OUT_PIECE.ToString(), out total_out_piece);
                //int.TryParse(item.TOTAL_GW_PIECE_All.ToString().Split(',')[1], out total_piece_all);
                int.TryParse(item.TOTAL_PIECE_C3.ToString(), out total_piece_c3);

                double.TryParse(item.TOTAL_CC.ToString(), out total_cc);
                double.TryParse(item.TOTAL_GW.ToString(), out total_gw);
                //double.TryParse(item.TOTAL_GW_PIECE_All.ToString().Split(',')[0], out total_gw_all);
                double.TryParse(item.TOTAL_TARIFF.ToString(), out total_tariff);

                row = sheet.CreateRow(rowCount);
                row.CreateCell(0).SetCellValue(item.DATADATE.ToString());
                row.CreateCell(1).SetCellValue(item.I_DATA_TYPE ?? "");
                row.CreateCell(2).SetCellValue(item.TOTAL_MAINNUMBER);
                row.CreateCell(3).SetCellValue(total_piece);
                row.CreateCell(4).SetCellValue(total_out_piece);
                row.CreateCell(5).SetCellValue(total_bag_number);
                row.CreateCell(6).SetCellValue(total_out_bag_number);
                row.CreateCell(7).CellFormula = $"F{rowCount + 1}-G{rowCount + 1}";
                row.CreateCell(8).CellFormula = $"H{rowCount + 1}/D{rowCount + 1}";
                row.CreateCell(9).SetCellValue(Math.Ceiling(total_gw));
                row.CreateCell(10).SetCellValue(total_count);



                row.GetCell(2).CellStyle = cs_Int;
                row.GetCell(3).CellStyle = cs_Int;
                row.GetCell(4).CellStyle = cs_Int;
                row.GetCell(5).CellStyle = cs_Int;
                row.GetCell(6).CellStyle = cs_Int;
                row.GetCell(7).CellStyle = cs_Int;
                row.GetCell(8).CellStyle = cs_Percent2;
                row.GetCell(9).CellStyle = cs_Int;
                row.GetCell(10).CellStyle = cs_Int;
                rowCount++;
            }

            foreach (var item in dt_Group_Type)
            {
                total_fee = 0;
                total_bag_number = 0;
                total_out_bag_number = 0;
                total_count = 0;
                total_tax_N = 0;
                total_tax_Y = 0;
                total_tax_C = 0;
                total_ccfee = 0;
                total_piece = 0;
                total_out_piece = 0;
                total_piece_all = 0;
                total_piece_c3 = 0;

                total_cc = 0;
                total_gw = 0;
                total_gw_all = 0;
                total_tariff = 0;

                int.TryParse(item.TOTAL_FEE.ToString(), out total_fee);
                int.TryParse(item.TOTAL_BAG_NUMBER.ToString(), out total_bag_number);
                int.TryParse(item.TOTAL_OUT_BAG_NUMBER.ToString(), out total_out_bag_number);
                int.TryParse(item.TOTAL_COUNT.ToString(), out total_count);
                int.TryParse(item.TOTAL_TAX_N.ToString(), out total_tax_N);
                int.TryParse(item.TOTAL_TAX_Y.ToString(), out total_tax_Y);
                int.TryParse(item.TOTAL_TAX_C.ToString(), out total_tax_C);
                int.TryParse(item.TOTAL_CCFEE.ToString(), out total_ccfee);
                int.TryParse(item.TOTAL_PIECE.ToString(), out total_piece);
                int.TryParse(item.TOTAL_OUT_PIECE.ToString(), out total_out_piece);
                //int.TryParse(item.TOTAL_GW_PIECE_All.ToString().Split(',')[1], out total_piece_all);
                int.TryParse(item.TOTAL_PIECE_C3.ToString(), out total_piece_c3);

                double.TryParse(item.TOTAL_CC.ToString(), out total_cc);
                double.TryParse(item.TOTAL_GW.ToString(), out total_gw);
                //double.TryParse(item.TOTAL_GW_PIECE_All.ToString().Split(',')[0], out total_gw_all);
                double.TryParse(item.TOTAL_TARIFF.ToString(), out total_tariff);

                row = sheet.CreateRow(rowCount);
                row.CreateCell(0).SetCellValue(item.DATADATE.ToString());
                row.CreateCell(1).SetCellValue(item.I_DATA_TYPE ?? "");
                row.CreateCell(2).SetCellValue(item.TOTAL_MAINNUMBER);
                row.CreateCell(3).SetCellValue(total_piece);
                row.CreateCell(4).SetCellValue(total_out_piece);
                row.CreateCell(5).SetCellValue(total_bag_number);
                row.CreateCell(6).SetCellValue(total_out_bag_number);
                row.CreateCell(7).CellFormula = $"F{rowCount + 1}-G{rowCount + 1}";
                row.CreateCell(8).CellFormula = $"H{rowCount + 1}/D{rowCount + 1}";
                row.CreateCell(9).SetCellValue(Math.Ceiling(total_gw));
                row.CreateCell(10).SetCellValue(total_count);

                row.GetCell(2).CellStyle = cs_Int;
                row.GetCell(3).CellStyle = cs_Int;
                row.GetCell(4).CellStyle = cs_Int;
                row.GetCell(5).CellStyle = cs_Int;
                row.GetCell(6).CellStyle = cs_Int;
                row.GetCell(7).CellStyle = cs_Int;
                row.GetCell(8).CellStyle = cs_Percent2;
                row.GetCell(9).CellStyle = cs_Int;
                row.GetCell(10).CellStyle = cs_Int;
                rowCount++;
            }
        }
    }
}
