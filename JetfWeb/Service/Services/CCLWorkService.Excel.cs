using NPOI.SS.UserModel;
using NPOI.SS.Util;
using NPOI.XSSF.UserModel;
using Service.Extensions;
using Service.Models.CCLWork;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace Service.Services
{
    /// <summary>空快清關主號明細表、拆袋明細表與掃貨上車交接單。</summary>
    public partial class CCLWorkService
    {
        IFont fontB;
        XSSFDataFormat format;
        XSSFFont font1;
        XSSFCellStyle cs_Title, cs_Title_Left, cs_Center, cs_Center_Blue, cs_Int, cs_Int_Blue, cs_Double, cs_Percent2, dateStyle;

        /// <summary>
        /// 空快清關主號明細表-Excel
        /// </summary>
        /// <param name="dt"></param>
        /// <returns></returns>
        public IWorkbook GetETLCCLMainDetailsWorkbook(string sDate, string eDate)
        {
            //空快清關明細表
            DataTable dt_Order_Cargo_Manifest = GetOrder_Cargo_Manifest(sDate, eDate);
            return BuildETLCCLMainDetailsWorkbook(dt_Order_Cargo_Manifest, sDate, eDate);
        }

        IWorkbook BuildETLCCLMainDetailsWorkbook(DataTable dt_Order_Cargo_Manifest, string sDate, string eDate)
        {
            string mawbNo;
            IWorkbook workbook = new XSSFWorkbook();
            //主號X類
            var dt_Group = from t in dt_Order_Cargo_Manifest.AsEnumerable()
                           group t by new { MawbNo = t.Field<string>("MawbNo") } into g
                           orderby g.Key.MawbNo
                           select new
                           {
                               MawbNo = g.Key.MawbNo,
                           };
            foreach (var item in dt_Group)
            {
                //主號
                mawbNo = item.MawbNo.ToString();
                if (mawbNo != "")
                {
                    //空快清關明細表
                    GetETLCCLMainDetailsSheet(workbook, dt_Order_Cargo_Manifest, mawbNo, $"捷豐清關主單資料({item.MawbNo})", sDate, eDate);
                }
                else
                {
                    //空快清關明細表
                    GetETLCCLMainDetailsSheet(workbook, dt_Order_Cargo_Manifest, mawbNo, $"捷豐清關主單資料(無主號)", sDate, eDate);
                }
            }
            return workbook;
        }

        /// <summary>
        /// 空快清關主號明細表-Excel-頁籤
        /// </summary>
        /// <param name="workbook"></param>
        /// <param name="dt_Details"></param>
        /// <param name="sheetName"></param>
        /// <param name="sDate"></param>
        /// <param name="eDate"></param>
        void GetETLCCLMainDetailsSheet(IWorkbook workbook, DataTable dt_Order_Cargo_Manifest, string mawbNo, string sheetName, string sDate, string eDate)
        {

            List<CargoManifestModel> dt_Details = (from t in dt_Order_Cargo_Manifest.AsEnumerable()
                                                   where t["MawbNo"].ToString() == mawbNo
                                                   orderby t["MawbNo"]
                                                   select new CargoManifestModel()
                                                   {
                                                       To = t["To"].ToString(),
                                                       Broker = t["Broker"].ToString(),
                                                       Date = t["Date"].ToString(),
                                                       BillingCode = t["BillingCode"].ToString(),
                                                       Tel = t["Tel"].ToString(),
                                                       Fax = t["Fax"].ToString(),
                                                       FlightNo = t["FlightNo"].ToString(),
                                                       MawbNo = t["MawbNo"].ToString(),
                                                       TotalCnt = t["TotalCnt"].ToString(),
                                                       TotalGrossWeight = t["TotalGrossWeight"].ToString(),
                                                       ItemNo = t["ItemNo"].ToString(),
                                                       MasterBagNo = t["MasterBagNo"].ToString(),
                                                       Ctn = t["Ctn"].ToString(),
                                                       GrossWeight = t["GrossWeight"].ToString(),
                                                       Description = t["Description"].ToString(),
                                                       DeclaredTo = t["DeclaredTo"].ToString(),
                                                       Remark = t["Remark"].ToString(),
                                                       Manifest_CrtDateTime = t["Manifest_CrtDateTime"].ToString()
                                                   }).ToList();

            //取得EXCEL格式
            GetWorkbookStyle(workbook);
            ISheet sheet = workbook.CreateSheet(sheetName);
            IRow row = sheet.CreateRow(0);
            row.CreateCell(0).SetCellValue("Cargo Manifest");

            row = sheet.CreateRow(1);
            row.CreateCell(0).SetCellValue("TO:");
            row.CreateCell(1).SetCellValue(dt_Details[0].To);
            row.CreateCell(3).SetCellValue("BROKER:");
            row.CreateCell(4).SetCellValue(dt_Details[0].Broker);
            row.CreateCell(5).SetCellValue("DATE:");
            row.CreateCell(6).SetCellValue(dt_Details[0].Date);

            row = sheet.CreateRow(2);
            row.CreateCell(0).SetCellValue("BILLING CODE:");
            row.CreateCell(1).SetCellValue(dt_Details[0].BillingCode);
            row.CreateCell(3).SetCellValue("TEL:");
            row.CreateCell(4).SetCellValue(dt_Details[0].Tel);
            row.CreateCell(5).SetCellValue("FAX:");
            row.CreateCell(6).SetCellValue(dt_Details[0].Fax);

            row = sheet.CreateRow(3);
            row.CreateCell(0).SetCellValue("FLIGHT NO.");
            row.CreateCell(1).SetCellValue(dt_Details[0].FlightNo);
            row.CreateCell(3).SetCellValue("MAWB.NO");
            row.CreateCell(4).SetCellValue(dt_Details[0].MawbNo);

            //表頭 
            row = sheet.CreateRow(4);
            row.CreateCell(0).SetCellValue("ITEM");
            row.CreateCell(1).SetCellValue("MASTER BAG NO.");
            row.CreateCell(2).SetCellValue("CTN");
            row.CreateCell(3).SetCellValue("G.W.");
            row.CreateCell(4).SetCellValue("DESCRIPTION");
            row.CreateCell(5).SetCellValue("DECLARED TO");
            row.CreateCell(6).SetCellValue("Remark");
            row.CreateCell(7).SetCellValue("原袋號進來日期");

            sheet.SetColumnWidth(0, 7000);
            sheet.SetColumnWidth(1, 7000);
            sheet.SetColumnWidth(2, 3000);
            sheet.SetColumnWidth(3, 3000);
            sheet.SetColumnWidth(4, 7000);
            sheet.SetColumnWidth(5, 7000);
            sheet.SetColumnWidth(6, 7000);
            sheet.SetColumnWidth(7, 7000);

            int irow = 5;
            int num;
            double dbl;
            foreach (var item in dt_Details)
            {
                row = sheet.CreateRow(irow);
                row.CreateCell(0).SetCellValue(irow - 4);
                row.CreateCell(1).SetCellValue(item.MasterBagNo);
                //件數
                if (int.TryParse(item.Ctn, out num))
                {
                    row.CreateCell(2).SetCellValue(num);
                }
                else
                {
                    row.CreateCell(2).SetCellValue(item.Ctn.ToString());
                }
                //GrossWeight
                if (double.TryParse(item.GrossWeight.ToString(), out dbl))
                {
                    row.CreateCell(3).SetCellValue(dbl);
                }
                else
                {
                    row.CreateCell(3).SetCellValue(item.GrossWeight.ToString());
                }
                row.CreateCell(4).SetCellValue(item.Description);
                row.CreateCell(5).SetCellValue(item.DeclaredTo);
                row.CreateCell(6).SetCellValue(item.Remark);
                if (item.Manifest_CrtDateTime != "")
                {
                    row.CreateCell(7).SetCellValue(Convert.ToDateTime(item.Manifest_CrtDateTime));
                    row.GetCell(7).CellStyle = dateStyle;
                }
                irow++;
            }
        }

        /// <summary>
        /// 已拆袋明細表-Excel
        /// </summary>
        /// <param name="dt"></param>
        /// <returns></returns>
        public IWorkbook GetB6FUnpackingDetailsWorkbook(string sDate, string eDate, string dataType)
        {
            IWorkbook workbook = new XSSFWorkbook();
            //B6F已拆袋明細資料
            DataTable dt = new DataTable();
            if (dataType == "TACT" || dataType == "FTZ" || dataType == "華儲通關" || dataType == "遠雄通關")
            {
                dt = GetB6F_Unpacking_Upload(sDate, eDate, dataType);
                //B6F已拆袋明細
                GetB6FUnpackingDetailsSheet(workbook, dt, "B6F已拆袋明細表", sDate, eDate);
            }
            else
            {
                dt = GetB6F_Sea_Unpacking_Upload(sDate, eDate, dataType);
                //B6F已拆袋明細
                GetB6FSeaUnpackingDetailsSheet(workbook, dt, "B6F已拆袋明細表", sDate, eDate);
            }
            return workbook;
        }

        /// <summary>
        /// 已拆袋明細-Excel-頁籤(空運)
        /// </summary>
        /// <param name="workbook"></param>
        /// <param name="dt_Details"></param>
        /// <param name="sheetName"></param>
        /// <param name="sDate"></param>
        /// <param name="eDate"></param>
        void GetB6FUnpackingDetailsSheet(IWorkbook workbook, DataTable dt, string sheetName, string sDate, string eDate)
        {
            //取得EXCEL格式
            GetWorkbookStyle(workbook);
            ISheet sheet = workbook.CreateSheet(sheetName);
            IRow row = sheet.CreateRow(0);
            row.CreateCell(0).SetCellValue("航班日期");
            row.CreateCell(1).SetCellValue("申請單位");
            row.CreateCell(2).SetCellValue("航班號");
            row.CreateCell(3).SetCellValue("主號");
            row.CreateCell(4).SetCellValue("袋號");
            row.CreateCell(5).SetCellValue("申請拆袋分提單號");
            row.CreateCell(6).SetCellValue("備註");
            row.CreateCell(7).SetCellValue("袋號掃描時間");
            row.CreateCell(8).SetCellValue("分提單號掃描時間");
            row.CreateCell(9).SetCellValue("袋號掃描人員");
            row.CreateCell(10).SetCellValue("分提單號掃描人員");
            row.CreateCell(11).SetCellValue("ZZZA上傳時間");

            sheet.SetColumnWidth(0, 3000);
            sheet.SetColumnWidth(1, 7000);
            sheet.SetColumnWidth(2, 3000);
            sheet.SetColumnWidth(3, 5000);
            sheet.SetColumnWidth(4, 5000);
            sheet.SetColumnWidth(5, 7000);
            sheet.SetColumnWidth(6, 5000);
            sheet.SetColumnWidth(7, 5000);
            sheet.SetColumnWidth(8, 5000);
            sheet.SetColumnWidth(9, 5000);
            sheet.SetColumnWidth(10, 5000);
            sheet.SetColumnWidth(11, 5000);

            DateTime scan_upload_time;
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                row = sheet.CreateRow(i + 1);
                row.CreateCell(0).SetCellValue(dt.Rows[i]["FLIGHTDATE"].ToString());
                row.CreateCell(1).SetCellValue(dt.Rows[i]["CUSTOMER"].ToString());
                row.CreateCell(2).SetCellValue(dt.Rows[i]["FLIGHTNUMBER"].ToString());
                row.CreateCell(3).SetCellValue(dt.Rows[i]["MAINNUMBER"].ToString());
                row.CreateCell(4).SetCellValue(dt.Rows[i]["BAGNO"].ToString());
                row.CreateCell(5).SetCellValue(dt.Rows[i]["TRACKINGNO"].ToString());
                row.CreateCell(6).SetCellValue(dt.Rows[i]["REMARK"].ToString());
                //袋號掃描時間
                if (DateTime.TryParse(dt.Rows[i]["SCAN_UPLOAD_TIME"].ToString(), out scan_upload_time))
                {
                    row.CreateCell(7).SetCellValue(scan_upload_time);
                    row.GetCell(7).CellStyle = dateStyle;
                }
                //分提單號掃描時間
                if (DateTime.TryParse(dt.Rows[i]["SCAN_UPLOAD_TIME2"].ToString(), out scan_upload_time))
                {
                    row.CreateCell(8).SetCellValue(scan_upload_time);
                    row.GetCell(8).CellStyle = dateStyle;
                }
                row.CreateCell(9).SetCellValue(dt.Rows[i]["SCAN_UPLOAD_OPE"].ToString());
                row.CreateCell(10).SetCellValue(dt.Rows[i]["SCAN_UPLOAD_OPE2"].ToString());
               
                //ZZZA上傳時間
                if (DateTime.TryParse(dt.Rows[i]["ZZZA_UPLOAD_TIME"].ToString(), out var zzza_upload_time))
                {
                    row.CreateCell(11).SetCellValue(zzza_upload_time);
                    row.GetCell(11).CellStyle = dateStyle;
                }
            }
        }

        /// <summary>
        /// 已拆袋明細-Excel-頁籤(海運)
        /// </summary>
        /// <param name="workbook"></param>
        /// <param name="dt_Details"></param>
        /// <param name="sheetName"></param>
        /// <param name="sDate"></param>
        /// <param name="eDate"></param>
        void GetB6FSeaUnpackingDetailsSheet(IWorkbook workbook, DataTable dt, string sheetName, string sDate, string eDate)
        {
            //取得EXCEL格式
            GetWorkbookStyle(workbook);
            ISheet sheet = workbook.CreateSheet(sheetName);
            IRow row = sheet.CreateRow(0);
            row.CreateCell(0).SetCellValue("作業地區");
            row.CreateCell(1).SetCellValue("主號");
            row.CreateCell(2).SetCellValue("分提單號");
            row.CreateCell(3).SetCellValue("PDT訊息");
            row.CreateCell(4).SetCellValue("掃描人員");
            row.CreateCell(5).SetCellValue("掃描時間");

            sheet.SetColumnWidth(0, 5000);
            sheet.SetColumnWidth(1, 7000);
            sheet.SetColumnWidth(2, 7000);
            sheet.SetColumnWidth(3, 7000);
            sheet.SetColumnWidth(4, 5000);
            sheet.SetColumnWidth(5, 5000);

            DateTime scan_upload_time;
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                row = sheet.CreateRow(i + 1);
                row.CreateCell(0).SetCellValue(dt.Rows[i]["DATATYPE"].ToString());
                row.CreateCell(1).SetCellValue(dt.Rows[i]["MAINNUMBER"].ToString());
                row.CreateCell(2).SetCellValue(dt.Rows[i]["TRACKINGNO"].ToString());
                row.CreateCell(3).SetCellValue(dt.Rows[i]["PDTMESSAGE"].ToString());
                row.CreateCell(4).SetCellValue(dt.Rows[i]["SCAN_UPLOAD_OPE"].ToString());
                //掃描時間
                if (DateTime.TryParse(dt.Rows[i]["SCAN_UPLOAD_TIME"].ToString(), out scan_upload_time))
                {
                    row.CreateCell(5).SetCellValue(scan_upload_time);
                    row.GetCell(5).CellStyle = dateStyle;
                }
            }
        }

        /// <summary>
        /// 拆袋作業明細表-Excel
        /// </summary>
        /// <param name="dt"></param>
        /// <returns></returns>
        public IWorkbook GetUnpackingDetailsWorkbook(string dataType, string sDate, string eDate)
        {
            IWorkbook workbook = new XSSFWorkbook();
            //拆袋明細資料
            DataTable dt = GetPdtUnpacking(dataType, sDate, eDate);
            //拆袋明細
            GetUnpackingDetailsSheet(workbook, dt, $"拆袋明細表", sDate, eDate);

            return workbook;
        }

        /// <summary>
        /// 拆袋作業明細表-Excel-頁籤
        /// </summary>
        /// <param name="workbook"></param>
        /// <param name="dt_Details"></param>
        /// <param name="sheetName"></param>
        /// <param name="sDate"></param>
        /// <param name="eDate"></param>
        void GetUnpackingDetailsSheet(IWorkbook workbook, DataTable dt, string sheetName, string sDate, string eDate)
        {
            //取得EXCEL格式
            GetWorkbookStyle(workbook);
            ISheet sheet = workbook.CreateSheet(sheetName);
            IRow row = sheet.CreateRow(0);
            row.CreateCell(0).SetCellValue("作業地區");
            row.CreateCell(1).SetCellValue("袋號");
            row.CreateCell(2).SetCellValue("分提單號");
            row.CreateCell(3).SetCellValue("作業人員");
            row.CreateCell(4).SetCellValue("作業時間");

            sheet.SetColumnWidth(0, 3000);
            sheet.SetColumnWidth(1, 5000);
            sheet.SetColumnWidth(2, 5000);
            sheet.SetColumnWidth(3, 5000);
            sheet.SetColumnWidth(4, 5000);

            DateTime uploadTime;
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                row = sheet.CreateRow(i + 1);
                row.CreateCell(0).SetCellValue(dt.Rows[i]["DataType"].ToString());
                row.CreateCell(1).SetCellValue(dt.Rows[i]["BagNo"].ToString());
                row.CreateCell(2).SetCellValue(dt.Rows[i]["TrackingNo"].ToString());
                row.CreateCell(3).SetCellValue(dt.Rows[i]["UploadOpe"].ToString());
                //作業時間
                if (DateTime.TryParse(dt.Rows[i]["UploadTime"].ToString(), out uploadTime))
                {
                    row.CreateCell(4).SetCellValue(uploadTime);
                    row.GetCell(4).CellStyle = dateStyle;
                }

            }
        }

        /// <summary>
        /// 掃貨上車交接派件公司明細表-Excel-Workbook
        /// </summary>
        /// <param name="trans">派件公司代號。</param>
        /// <param name="dataType">倉儲。</param>
        /// <param name="sDate"></param>
        /// <param name="eDate"></param>
        /// <returns></returns>
        public IWorkbook GetScanCargoDetailsWorkbook(string trans, string dataType, string sDate, string eDate)
        {
            var result = _scanCargoCustomerService.GetScanCargoCustomerDetailsPdf(trans, dataType, sDate, eDate);

            DataTable dt = result.Item1;
            DataTable dt_Exclude = result.Item2;

            IWorkbook workbook = GetScanCargoDetailsWorkbook(dt, dt_Exclude);
            //拆袋作業差異表
            DataTable dt_Diff = GetClearanceInfoScanCargoDetails(dataType, sDate, eDate);
            //客戶名稱
            DataTable dt_Cust = GetClearanceInfoScanCargoCustomer(dataType, sDate, eDate);
            GetClearanceInfoScanCargoDetailsSheet(workbook, dt_Diff, dt_Cust, GetProcess);

            return workbook;
        }

        IWorkbook GetScanCargoDetailsWorkbook(DataTable dt,DataTable dt_Exclude)
        {
            IWorkbook workbook = new XSSFWorkbook();
            //取得Excel樣式
            GetWorkbookStyle(workbook);
            //取得交接單統計表Sheet
            GetHandoverReportSheet(workbook, dt);
            //取得交接單明細表Sheet
            GetHandoverDetailSheet(workbook, "交接單明細表", dt);
            //取得排除空快回倉明細Sheet
            GetHandoverDetailSheet(workbook, "排除空快回倉明細", dt_Exclude);
            return workbook;
        }

        /// <summary>
        /// 取得交接單統計表Sheet
        /// </summary>
        /// <param name="workbook"></param>
        /// <param name="dt"></param>
        /// <returns></returns>
        ISheet GetHandoverReportSheet(IWorkbook workbook, DataTable dt)
        {
            int irow, subTotal;
            ISheet sheet = workbook.CreateSheet("交接單統計表");
            //表頭  
            IRow row = sheet.CreateRow(0);
            row.CreateCell(0).SetCellValue("交接單統計表");
            sheet.AddMergedRegion(new CellRangeAddress(0, 0, 0, 2));
            row.GetCell(0).CellStyle = cs_Center;

            row = sheet.CreateRow(1);
            row.CreateCell(0).SetCellValue("派件公司");
            row.CreateCell(1).SetCellValue("客戶");
            row.CreateCell(2).SetCellValue("件數");

            row.GetCell(0).CellStyle = cs_Center;
            row.GetCell(1).CellStyle = cs_Center;
            row.GetCell(2).CellStyle = cs_Center;

            sheet.SetColumnWidth(0, 6000);
            sheet.SetColumnWidth(1, 6000);
            sheet.SetColumnWidth(2, 4000);

            irow = 2;
            var transNameGroup = dt.AsEnumerable().GroupBy(t => new { TransName = t.Field<string>("TransName") });
            foreach (var item in transNameGroup)
            {
                var dt_Group = from t in dt.AsEnumerable()
                               where t.Field<string>("TransName") == item.Key.TransName
                               group t by new { TransName = t.Field<string>("TransName"), DESPATCHNAME = t.Field<string>("DESPATCHNAME") } into g
                               orderby g.Key.TransName, g.Key.DESPATCHNAME
                               select new
                               {
                                   TransName = g.Key.TransName,
                                   DESPATCHNAME = g.Key.DESPATCHNAME,
                                   TotalCount = g.Count()
                               };
                subTotal = 0;
                foreach (var item2 in dt_Group)
                {
                    row = sheet.CreateRow(irow);
                    row.CreateCell(0).SetCellValue(item2.TransName);
                    row.CreateCell(1).SetCellValue(item2.DESPATCHNAME);
                    row.CreateCell(2).SetCellValue(item2.TotalCount);
                    row.GetCell(0).CellStyle = cs_Title_Left;
                    row.GetCell(1).CellStyle = cs_Title_Left;
                    row.GetCell(2).CellStyle = cs_Int;
                    subTotal += item2.TotalCount;
                    irow++;
                }
                //小計
                row = sheet.CreateRow(irow);
                row.CreateCell(0).SetCellValue("小計");
                row.CreateCell(2).SetCellValue(subTotal);
                row.GetCell(0).CellStyle = cs_Center_Blue;
                row.GetCell(2).CellStyle = cs_Int_Blue;
                irow++;
            }
            return sheet;
        }

        /// <summary>
        /// 取得交接單明細表Sheet
        /// </summary>
        /// <param name="workbook"></param>
        /// <param name="dt"></param>
        /// <returns></returns>
        ISheet GetHandoverDetailSheet(IWorkbook workbook,string sheetName, DataTable dt)
        {
            int irow, subTotal;
            ISheet sheet = workbook.CreateSheet(sheetName);
            //表頭  
            IRow row = sheet.CreateRow(0);
            row.CreateCell(0).SetCellValue("客戶");
            row.CreateCell(1).SetCellValue("派件公司");
            row.CreateCell(2).SetCellValue("交接單號");
            row.CreateCell(3).SetCellValue("外箱條碼");
            row.CreateCell(4).SetCellValue("訂單號碼");
            row.CreateCell(5).SetCellValue("交艙時間");

            row.GetCell(0).CellStyle = cs_Center;
            row.GetCell(1).CellStyle = cs_Center;
            row.GetCell(2).CellStyle = cs_Center;
            row.GetCell(3).CellStyle = cs_Center;
            row.GetCell(4).CellStyle = cs_Center;
            row.GetCell(5).CellStyle = cs_Center;

            sheet.SetColumnWidth(0, 6000);
            sheet.SetColumnWidth(1, 6000);
            sheet.SetColumnWidth(2, 6000);
            sheet.SetColumnWidth(3, 6000);
            sheet.SetColumnWidth(4, 6000);
            sheet.SetColumnWidth(5, 6000);
            if (dt.Rows.Count > 0)
            {
                //排序
                dt.DefaultView.Sort = "TransName,DESPATCHNAME";
                dt = dt.DefaultView.ToTable();

                irow = 1;
                for (int i = 0; i < dt.Rows.Count; i++)
                {
                    row = sheet.CreateRow(irow);
                    row.CreateCell(0).SetCellValue(dt.Rows[i]["DESPATCHNAME"].ToString());
                    row.CreateCell(1).SetCellValue(dt.Rows[i]["TransName"].ToString());
                    row.CreateCell(2).SetCellValue(dt.Rows[i]["Data"].ToString());
                    row.CreateCell(3).SetCellValue(dt.Rows[i]["FIELD_X"].ToString());
                    row.CreateCell(4).SetCellValue(dt.Rows[i]["TRACKINGNO"].ToString());
                    row.CreateCell(5).SetCellValue(dt.Rows[i]["ArrivalTime"].ToString());
                    irow++;
                }
            }

            return sheet;
        }

        /// <summary>
        /// 拆袋作業差異表
        /// </summary>
        /// <param name="workbook"></param>
        /// <param name="dt"></param>
        /// <param name="getProcess">依併袋號取得處置分類。</param>
        /// <returns></returns>
        ISheet GetClearanceInfoScanCargoDetailsSheet(IWorkbook workbook, DataTable dt,DataTable dt_Cust, Func<List<string>, Dictionary<string, string>> getProcess)
        {
            int irow;

            ISheet sheet = workbook.CreateSheet("刷槍作業差異表");
            //表頭  
            IRow row = sheet.CreateRow(0);
            row.CreateCell(0).SetCellValue("主號");
            row.CreateCell(1).SetCellValue("客戶");
            row.CreateCell(2).SetCellValue("入倉袋數");
            row.CreateCell(3).SetCellValue("現場實際刷貨");
            row.CreateCell(4).SetCellValue("查驗袋數");
            row.CreateCell(5).SetCellValue("查驗的袋號");
            row.CreateCell(6).SetCellValue("差異");
            row.CreateCell(7).SetCellValue("差異的袋號");
            row.CreateCell(8).SetCellValue("差異的分號");
            row.CreateCell(9).SetCellValue("備註");

            sheet.SetColumnWidth(0,5000);
            sheet.SetColumnWidth(1, 8000);
            sheet.SetColumnWidth(2, 5000);
            sheet.SetColumnWidth(3, 5000);
            sheet.SetColumnWidth(4,5000);
            sheet.SetColumnWidth(5, 10000);
            sheet.AutoSizeColumn(6);
            sheet.SetColumnWidth(7,10000);
            sheet.SetColumnWidth(8, 10000);
            sheet.SetColumnWidth(9, 5000);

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

            var dt_Group = (from t in dt.AsEnumerable()
                           group t by new { MAIN_NUMBER = t.Field<string>("MAIN_NUMBER") } into g
                           orderby g.Key.MAIN_NUMBER
                           select new
                           {
                               MainNumber = g.Key.MAIN_NUMBER,
                               TotalCount = g.Count(),
                               ScanCount = g.Where(m => m.Field<string>("Data") != null).Count(),
                               CheckCount = g.Where(m => m.Field<string>("Data") == null && m.Field<DateTime?>("SIGN_OUT_TIME") == null).Count(),
                               CheckBagNumber = string.Join(",", g.Where(m => m.Field<string>("Data") == null && m.Field<DateTime?>("SIGN_OUT_TIME") == null)
                                                     .Select(m => m.Field<string>("BAG_NUMBER"))),
                               DiffCount = g.Where(m => m.Field<string>("Data") == null && m.Field<DateTime?>("SIGN_OUT_TIME") != null).Count(),
                               DiffList = g.Where(m => m.Field<string>("Data") == null && m.Field<DateTime?>("SIGN_OUT_TIME") != null)
                                                     .Select(m => new {
                                                         BagNumber = m.Field<string>("BAG_NUMBER"),
                                                         //相同袋號大於1筆 不顯示分提單號
                                                         MergeNumber = g.Count(x => x.Field<string>("BAG_NUMBER") == m.Field<string>("BAG_NUMBER")) > 1
                                                                       ? ""
                                                                       : m.Field<string>("MERGE_NUMBER")
                                                     }).Distinct().ToList(),
                           }).ToList();

            //取得處置說明
            var processTypeRemark = new Dictionary<string, string>
            {
                { "3", "公司名義" },
                { "4", "現場轉出" }
            };
            var list = dt_Group.SelectMany(t => 
             t.DiffList.Where(r => string.IsNullOrEmpty(r.MergeNumber) == false)
            .Select(r => r.MergeNumber))
            .ToList();

            var process = getProcess(list);


            irow = 1;
            var transNameGroup = dt.AsEnumerable().GroupBy(t => new { TransName = t.Field<string>("TransName") });

            var wrapStyle = NpoiStyle.WrapStyle(workbook);

            foreach (var item in dt_Group)
            {
                //客戶
                var customer = (from r in dt_Cust.AsEnumerable()
                               where r.Field<string>("MAIN_NUMBER") == item.MainNumber
                               select r.Field<string>("DESPATCHNAME")).ToList();

                int startRow = irow; // 記錄合併起始行
                int diffCount = item.DiffList.Count; // DiffList 數量決定要往下合併的列數
                int endRow = startRow + (diffCount > 0 ? diffCount - 1 : 0); // 結束行

                row = sheet.CreateRow(irow);
                row.CreateCell(0).SetCellValue(item.MainNumber);
                row.CreateCell(1).SetCellValue(string.Join("，", customer));
                row.CreateCell(2).SetCellValue(item.TotalCount);
                row.CreateCell(3).SetCellValue(item.ScanCount);
                row.CreateCell(4).SetCellValue(item.CheckCount);
                row.CreateCell(5).SetCellValue(item.CheckBagNumber);
                row.CreateCell(6).SetCellValue(item.DiffCount);

                foreach (var diff in item.DiffList)
                {
                    row = sheet.GetRow(irow) ?? sheet.CreateRow(irow);
                    row.CreateCell(7).SetCellValue(diff.BagNumber);
                    row.CreateCell(8).SetCellValue(diff.MergeNumber);
                    if (process.ContainsKey(diff.MergeNumber))
                    {
                        var processType = process[diff.MergeNumber];
                        row.CreateCell(9).SetCellValue(processTypeRemark[processType]);
                    }

                    irow++;
                }

                // 合併 A~G 欄 (0~6 欄)
                if (diffCount > 1)
                {
                    for (int col = 0; col <= 6; col++) // 0~6欄合併
                    {
                        var mergeRegion = new NPOI.SS.Util.CellRangeAddress(startRow, endRow, col, col);
                        sheet.AddMergedRegion(mergeRegion);
                    }
                }

                // 若 DiffList 為空，手動遞增 irow
                if (item.DiffList.Count == 0)
                {
                    irow++;
                }
            }
            return sheet;
        }

        /// <summary>
        /// Excel Style
        /// </summary>
        /// <param name="workbook"></param>
        void GetWorkbookStyle(IWorkbook workbook)
        {
            //藍色的Style
            fontB = workbook.CreateFont();
            fontB.Color = NPOI.SS.UserModel.IndexedColors.Blue.Index;
            fontB.FontName = "微軟正黑體";
            fontB.FontHeightInPoints = 12;
            font1 = (XSSFFont)workbook.CreateFont();
            font1.FontName = "微軟正黑體";
            font1.FontHeightInPoints = 12;
            //標題
            cs_Title = (XSSFCellStyle)workbook.CreateCellStyle();
            cs_Title.Alignment = NPOI.SS.UserModel.HorizontalAlignment.Center;
            cs_Title.VerticalAlignment = NPOI.SS.UserModel.VerticalAlignment.Center;
            //標題
            cs_Title_Left = (XSSFCellStyle)workbook.CreateCellStyle();
            cs_Title_Left.Alignment = NPOI.SS.UserModel.HorizontalAlignment.Left;
            cs_Title_Left.VerticalAlignment = NPOI.SS.UserModel.VerticalAlignment.Center;
            //cs_Title.BorderTop = BorderStyle.Thin;
            //cs_Title.BorderBottom = BorderStyle.Thin;
            //cs_Title.BorderLeft = BorderStyle.Thin;
            //cs_Title.BorderRight = BorderStyle.Thin;
            cs_Title_Left.SetFont(font1);

            cs_Center = (XSSFCellStyle)workbook.CreateCellStyle();
            cs_Center.WrapText = true;//設置換行這個要先設置
            cs_Center.Alignment = NPOI.SS.UserModel.HorizontalAlignment.Center;
            cs_Center.VerticalAlignment = NPOI.SS.UserModel.VerticalAlignment.Center;
            cs_Center.SetFont(font1);
            //cs_Center.BorderTop = BorderStyle.Thin;
            //cs_Center.BorderBottom = BorderStyle.Thin;
            //cs_Center.BorderLeft = BorderStyle.Thin;
            //cs_Center.BorderRight = BorderStyle.Thin;

            cs_Center_Blue = (XSSFCellStyle)workbook.CreateCellStyle();
            cs_Center_Blue.Alignment = NPOI.SS.UserModel.HorizontalAlignment.Center;
            cs_Center_Blue.VerticalAlignment = NPOI.SS.UserModel.VerticalAlignment.Center;
            //cs_Center_Blue.BorderTop = BorderStyle.Thin;
            //cs_Center_Blue.BorderBottom = BorderStyle.Thin;
            //cs_Center_Blue.BorderLeft = BorderStyle.Thin;
            //cs_Center_Blue.BorderRight = BorderStyle.Thin;
            cs_Center_Blue.SetFont(fontB);

            format = (XSSFDataFormat)workbook.CreateDataFormat();
            cs_Int = (XSSFCellStyle)workbook.CreateCellStyle();
            //cs_Int.BorderTop = BorderStyle.Thin;
            //cs_Int.BorderBottom = BorderStyle.Thin;
            //cs_Int.BorderLeft = BorderStyle.Thin;
            //cs_Int.BorderRight = BorderStyle.Thin;
            cs_Int.DataFormat = format.GetFormat("#,##0");
            cs_Int.SetFont(font1);

            cs_Int_Blue = (XSSFCellStyle)workbook.CreateCellStyle();
            //cs_Int_Blue.BorderTop = BorderStyle.Thin;
            //cs_Int_Blue.BorderBottom = BorderStyle.Thin;
            //cs_Int_Blue.BorderLeft = BorderStyle.Thin;
            //cs_Int_Blue.BorderRight = BorderStyle.Thin;
            cs_Int_Blue.DataFormat = format.GetFormat("#,##0");
            cs_Int_Blue.SetFont(fontB);

            cs_Double = (XSSFCellStyle)workbook.CreateCellStyle();
            //cs_Double.BorderTop = BorderStyle.Thin;
            //cs_Double.BorderBottom = BorderStyle.Thin;
            //cs_Double.BorderLeft = BorderStyle.Thin;
            //cs_Double.BorderRight = BorderStyle.Thin;
            cs_Double.DataFormat = format.GetFormat("#,##0.000");

            cs_Percent2 = (XSSFCellStyle)workbook.CreateCellStyle();
            //cs_Percent.BorderTop = NPOI.SS.UserModel.BorderStyle.Thin;
            //cs_Percent.BorderBottom = NPOI.SS.UserModel.BorderStyle.Thin;
            //cs_Percent.BorderLeft = NPOI.SS.UserModel.BorderStyle.Thin;
            //cs_Percent.BorderRight = NPOI.SS.UserModel.BorderStyle.Thin;
            cs_Percent2.DataFormat = format.GetFormat("0.000%");
            cs_Percent2.SetFont(font1);

            dateStyle = (XSSFCellStyle)workbook.CreateCellStyle();
            dateStyle.DataFormat = format.GetFormat("yyyy/mm/dd hh:mm:ss");

        }
    }
}
