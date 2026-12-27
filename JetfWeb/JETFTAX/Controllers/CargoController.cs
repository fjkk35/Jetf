using NLog;
using Service.Files;
using JETFTAX.Extensions;
using JETFTAX.Models;
using NPOI.SS.UserModel;
using Service.EnumTax;
using Service.Models;
using Service.Services;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class CargoController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileDownloadService _downloads;
        private readonly FileStorageService _storage;
        private readonly ICurrentUser _currentUser;
        private readonly CargoService _cargoService;
        private readonly CustomerService _customerService;

        public CargoController(
            CargoService cargoService,
            CustomerService customerService,
            ICurrentUser currentUser,
            FileDownloadService downloads,
            FileStorageService storage)
        {
            _downloads = downloads;
            _storage = storage;
            _currentUser = currentUser;
            _cargoService = cargoService;
            _customerService = customerService;
        }


        /// <summary>
        /// 貨況查詢-下載處置說明檔案
        /// </summary>
        /// <param name="filePath">處置附件路徑。</param>
        /// <param name="fileName"></param>
        /// <returns></returns>
        [UserAuthorize(Authority.SearchCargo)]
        public ActionResult DownloadFile(string filePath, string fileName)
        {
            return _storage.OpenAttachment(filePath).DownloadAttachment(fileName);
        }

        /// <summary>
        /// 貨況查詢-取得稅金編號Pdf
        /// </summary>
        /// <param name="taxNumber"></param>
        /// <param name="token"></param>
        /// <returns></returns>
        [HttpGet]
        [UserAuthorize(Authority.SearchCargo)]
        public ActionResult GetTaxNumberPdf(string taxNumber)
        {
            try
            {
                //紀錄LOG
                _cargoService.InsertLog_Cargo_Status(new LogCargoStatusModel()
                {
                    Dlv_Inv = taxNumber,
                    Remark = "稅單查詢",
                    Search_Time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    User_Ip = Request.GetClientIpAddress(),
                    User_Id = _currentUser.UserId
                });

                var content = _cargoService.GetTaxPdf(taxNumber);
                if (content == null) return Content("查無資料");
                return InlinePdf(content, "稅單.pdf");
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "貨況查詢-取得稅金編號Pdf時發生錯誤");
                return Content(ex.Message);
            }
        }

        /// <summary>
        /// 貨況查詢-查看簽收單圖片
        /// </summary>
        /// <param name="cargoNumber"></param>
        /// <returns></returns>
        [HttpGet]
        [UserAuthorize(Authority.SearchCargo)]
        public ActionResult CargoSignReceipt(string cargoNumber)
        {
            CargoSignReceiptViewModel vm = new CargoSignReceiptViewModel();
            vm.UrlList = _cargoService.GetSignReceipts(cargoNumber)
                .Select(content => new UrlItem() { Url = Convert.ToBase64String(content) })
                .ToList();
            //紀錄LOG
            _cargoService.InsertLog_Cargo_Status(new LogCargoStatusModel()
            {
                Dlv_Inv = cargoNumber,
                Remark = "簽收單查詢",
                Search_Time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                User_Ip = Request.GetClientIpAddress(),
                User_Id = _currentUser.UserId
            });

            return View(vm);
        }

        /// <summary>
        /// 批量貨況查詢蝦皮明細表
        /// </summary>
        /// <returns></returns>
        [UserAuthorize(Authority.BatchSearchCargoShopee)]
        public ActionResult BatchSearchCargoShopee()
        {
            return View();
        }

        /// <summary>
        /// 批量貨況查詢蝦皮明細表上傳
        /// </summary>
        /// <param name="file"></param>
        /// <param name="vm"></param>
        /// <returns></returns>
        [UserAuthorize(Authority.BatchSearchCargoShopee)]
        [HttpPost]
        public JsonResult BatchSearchCargoShopee(IFormFile file)
        {
            ResponseModel resopnseModel = new ResponseModel();
            try
            {
                string fileType, filePath;
                if (file.HasContent())
                {
                    fileType = Path.GetExtension(file.FileName);
                    if (fileType != ".xlsx")
                    {
                        resopnseModel.status = Status.error;
                        resopnseModel.msg = "副檔名需為xlsx";
                    }

                    if (resopnseModel.status != Status.error)
                    {
                        filePath = _storage.SaveUpload(file);
                        //寫入資料
                        resopnseModel = _cargoService.BatchSearchCargo2(filePath, Path.GetFileName(filePath), _currentUser.UserId);
                    }
                }
                else
                {
                    resopnseModel.status = Status.error;
                    resopnseModel.msg = "未選擇檔案";
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "批量貨況查詢蝦皮明細表上傳時發生錯誤");
                resopnseModel.status = Status.error;
                resopnseModel.msg = ex.Message;
            }

            return Json(resopnseModel);
        }

        /// <summary>
        /// 批量貨況查詢蝦皮明細表Excel
        /// </summary>
        /// <param name="upload_time"></param>
        /// <param name="upload_ope"></param>
        /// <returns></returns>
        [UserAuthorize(Authority.BatchSearchCargoShopee)]
        public ActionResult BatchSearchCargoShopeeExcel(string upload_time, string upload_ope)
        {
            string fileName = "";
            var handle = string.Empty;
            string msg = "";
            IWorkbook workbook;
            try
            {
                workbook = _cargoService.GetBatchSearchCargoShopeeWorkbook(upload_time, upload_ope);
                fileName = $"CNCB Return List-{DateTime.Now.ToString("yyyyMMdd")}.xlsx";
                handle = _downloads.Save(workbook);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "批量貨況查詢蝦皮明細表Excel時發生錯誤");
                msg = ex.Message;
            }

            return Json(new { fileGuid = handle, fileName = fileName, msg = msg });
        }


        /// <summary>
        /// 處置說明下載
        /// </summary>
        /// <returns></returns>
        [UserAuthorize(Authority.DownloadProcess)]
        public ActionResult DownloadProcess()
        {
            string custId, custName;
            var vm = new DownloadProcessViewModel();
            vm.sDate = DateTime.Now.ToString("yyyy-MM-dd");
            vm.eDate = DateTime.Now.ToString("yyyy-MM-dd");
            //客戶
            var dt_CustList = _customerService.GetCustomerList();

            var customerList = new List<SelectListItem>();
            customerList.Add(new SelectListItem() { Text = "全部", Value = "All" });
            for (int i = 0; i < dt_CustList.Rows.Count; i++)
            {
                custId = dt_CustList.Rows[i]["CUST_ID"].ToString().Trim();
                custName = $"{dt_CustList.Rows[i]["TRAN_TYPE"].ToString()}-{dt_CustList.Rows[i]["CUSTOMER"].ToString()}";
                customerList.Add(new SelectListItem() { Text = custName, Value = custId });
            }
            vm.ddlCustomerList = customerList;

            //分類
            var typeList = new List<SelectListItem>();
            typeList.Add(new SelectListItem() { Text = "全部", Value = "All" });
            typeList.Add(new SelectListItem() { Text = "貨況", Value = "1" });
            typeList.Add(new SelectListItem() { Text = "退運", Value = "2" });
            typeList.Add(new SelectListItem() { Text = "錯單公司名義收單", Value = "3" });
            typeList.Add(new SelectListItem() { Text = "現場轉出", Value = "4" });
            typeList.Add(new SelectListItem() { Text = "公司名義不回艙", Value = "5" });

            //分類
            var finistList = new List<SelectListItem>();
            finistList.Add(new SelectListItem() { Text = "全部", Value = "All" });
            finistList.Add(new SelectListItem() { Text = "結案", Value = "Y" });
            finistList.Add(new SelectListItem() { Text = "未結案", Value = "N" });

            vm.ddlProcessTypeList = typeList;
            vm.ddlFinistList = finistList;
            return View(vm);
        }

        /// <summary>
        ///  處置說明下載 Excel
        /// </summary>
        /// <param name="vm"></param>
        /// <returns></returns>
        [UserAuthorize(Authority.DownloadProcess)]
        public ActionResult ProcessExcel(DownloadProcessViewModel vm)
        {
            var sDate = Convert.ToDateTime(vm.sDate).ToString("yyyyMMdd");
            var eDate = Convert.ToDateTime(vm.eDate).ToString("yyyyMMdd");
            var report = _cargoService.ProcessReport(vm.custId, sDate, eDate, vm.ProcessType, vm.Finish);
            if (report.status == Status.error)
                return Json(new { msg = report.msg });

            IWorkbook workbook = _cargoService.GetProcessWorkbook(report.Rows);

            string fileName = "";

            fileName = $"{sDate}~{eDate}-處置說明.xlsx";

            var handle = _downloads.Save(workbook);

            return Json(new { fileGuid = handle, fileName = fileName, msg = report.msg });
        }
    }
}
