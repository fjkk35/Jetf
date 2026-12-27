using NLog;
using Service.Files;
using JETFTAX.Extensions;
using JETFTAX.Models.CCLWork;
using JETFTAX.Models.EtlClearanceDetails;
using NPOI.SS.UserModel;
using Service.EnumTax;
using Service.Models;
using Service.Services;
using Service.Services.EtlClearanceDetails;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class CCLWorkController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileDownloadService _downloads;
        private readonly FileStorageService _storage;
        private readonly ICurrentUser _currentUser;
        private readonly EtlClearanceDetailsService _etlClearanceDetailsService;
        private readonly CCLWorkService _cclWorkService;

        public CCLWorkController(
            EtlClearanceDetailsService etlClearanceDetailsService,
            CCLWorkService cclWorkService,
            ICurrentUser currentUser,
            FileDownloadService downloads,
            FileStorageService storage)
        {
            _downloads = downloads;
            _storage = storage;
            _currentUser = currentUser;
            _etlClearanceDetailsService = etlClearanceDetailsService;
            _cclWorkService = cclWorkService;
        }


        /// <summary>
        /// 空快清關主號明細表
        /// </summary>
        /// <returns></returns>
        //[UserAuthorize("1", "4", "6")]
        [UserAuthorize(Authority.EtlClearanceMainDetails)]
        public ActionResult ETLCCLMainDetails()
        {
            EtlClearanceDetailsViewModel vm = new EtlClearanceDetailsViewModel();
            vm.sDate = DateTime.Now.ToString("yyyy-MM-dd") + " 00:00";
            vm.eDate = DateTime.Now.ToString("yyyy-MM-dd") + " 23:59";
            vm.dataTime = "EditDateTime";
            return View(vm);
        }

        /// <summary>
        /// 空快清關主號明細表-Excel
        /// </summary>
        /// <param name="vm"></param>
        /// <returns></returns>
        //[UserAuthorize("1", "4")]
        [UserAuthorize(Authority.EtlClearanceMainDetails)]
        public ActionResult ETLCCLMainDetailsExcel(EtlClearanceDetailsViewModel vm)
        {
            string sDate = vm.sDate;
            string eDate = vm.eDate;
            string fileName = $"{sDate}～{eDate}-空快清關主號明細表.xlsx";
            var handle = string.Empty;
            string msg = "";
            IWorkbook workbook;
            try
            {
                workbook = _cclWorkService.GetETLCCLMainDetailsWorkbook(sDate, eDate);
                handle = _downloads.Save(workbook);

                //紀錄LOG
                _etlClearanceDetailsService.InsertLog_ClearanceWork(new LogClearanceWork()
                {
                    WorkName = "空快清關主號明細表",
                    DownloadTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    Ip = Request.GetClientIpAddress(),
                    UserId = _currentUser.UserId
                });
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "空快清關主號明細表-Excel時發生錯誤");
                msg = ex.Message;
            }
            return Json(new { fileGuid = handle, fileName = fileName, msg = msg });
        }

        /// <summary>
        /// 上傳拆袋資料
        /// </summary>
        /// <returns></returns>
        //[UserAuthorize("1", "2", "4", "6")]
        [UserAuthorize(Authority.UploadUnpackingBagNo)]
        public ActionResult UploadFileB6F()
        {
            List<SelectListItem> sourceList = new List<SelectListItem>();
            sourceList.Add(new SelectListItem() { Text = "海運", Value = "SEA" });
            sourceList.Add(new SelectListItem() { Text = "空運", Value = "ETL" });
            UploadFileB6FViewModel vm = new UploadFileB6FViewModel()
            {
                ddlSourceList = sourceList
            };
            return View(vm);
        }

        /// <summary>
        /// 上傳拆袋資料-檔案
        /// </summary>
        /// <param name="file"></param>
        /// <param name="vm"></param>
        /// <returns></returns>
        [HttpPost]
        //[UserAuthorize("1", "2", "4", "6")]
        [UserAuthorize(Authority.UploadUnpackingBagNo)]
        public JsonResult UploadFileB6F(IFormFile file, UploadFileB6FViewModel vm)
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
                        resopnseModel = _cclWorkService.UploadFileB6F(filePath, vm.source, _currentUser.UserId);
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
                Logger.Error(ex, "上傳拆袋資料-檔案時發生錯誤");
                resopnseModel.status = Status.error;
                resopnseModel.msg = ex.Message;
            }

            return Json(resopnseModel);
        }

        /// <summary>
        /// 已拆袋明細表
        /// </summary>
        /// <returns></returns>
        [UserAuthorize(Authority.UnpackingBagNoDetails)]
        public ActionResult B6FUnpackingDetails()
        {
            B6FUnpackingDetailsViewModel vm = new B6FUnpackingDetailsViewModel();
            DateTime date = DateTime.Now;
            vm.sDate = $"{date.ToString("yyyy-MM-dd")} 00:00";
            vm.eDate = $"{date.ToString("yyyy-MM-dd")} 23:59";
            DataTable dt_DataType = _cclWorkService.GetPdtDataType();
            List<SelectListItem> dataTypeList = new List<SelectListItem>();
            foreach (DataRow item in dt_DataType.Rows)
            {
                dataTypeList.Add(new SelectListItem() { Text = item["DataType"].ToString(), Value = item["DataType"].ToString() });
            }
            vm.ddlDataTypeList = dataTypeList;
            return View(vm);
        }

        /// <summary>
        /// 已拆袋明細表-Excel
        /// </summary>
        /// <param name="vm"></param>
        /// <returns></returns>
        [UserAuthorize(Authority.UnpackingBagNoDetails)]
        public ActionResult B6FUnpackingDetailsExcel(B6FUnpackingDetailsViewModel vm)
        {
            string sDate = vm.sDate;
            string eDate = vm.eDate;
            string fileName = $"{sDate}~{eDate}-B6F已拆袋明細表.xlsx";
            var handle = string.Empty;
            string msg = "";
            IWorkbook workbook;
            try
            {
                workbook = _cclWorkService.GetB6FUnpackingDetailsWorkbook(sDate, eDate, vm.dataType);
                handle = _downloads.Save(workbook);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "已拆袋明細表-Excel時發生錯誤");
                msg = ex.Message;
            }
            return Json(new { fileGuid = handle, fileName = fileName, msg = msg });
        }

        /// <summary>
        /// 拆袋作業明細表
        /// </summary>
        /// <returns></returns>
        [UserAuthorize(Authority.UnpackingBagNoWorkDetails)]
        public ActionResult UnpackingDetails()
        {
            UnpackingDetailsViewModel vm = new UnpackingDetailsViewModel();
            DateTime date = DateTime.Now;
            vm.sDate = $"{date.ToString("yyyy-MM-dd")} 00:00";
            vm.eDate = $"{date.ToString("yyyy-MM-dd")} 23:59";
            DataTable dt_DataType = _cclWorkService.GetPdtDataType();
            List<SelectListItem> dataTypeList = new List<SelectListItem>();
            foreach (DataRow item in dt_DataType.Rows)
            {
                dataTypeList.Add(new SelectListItem() { Text = item["DataType"].ToString(), Value = item["DataType"].ToString() });
            }
            vm.ddlDataTypeList = dataTypeList;
            return View(vm);
        }

        /// <summary>
        /// 拆袋作業明細表-Excel
        /// </summary>
        /// <param name="vm"></param>
        /// <returns></returns>
        [UserAuthorize(Authority.UnpackingBagNoWorkDetails)]
        public ActionResult UnpackingDetailsExcel(UnpackingDetailsViewModel vm)
        {
            string dataType = vm.dataType;
            string sDate = vm.sDate;
            string eDate = vm.eDate;
            string fileName = $"{sDate}~{eDate}-拆袋明細表.xlsx";
            var handle = string.Empty;
            string msg = "";
            IWorkbook workbook;
            try
            {
                workbook = _cclWorkService.GetUnpackingDetailsWorkbook(dataType, sDate, eDate);
                handle = _downloads.Save(workbook);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "拆袋作業明細表-Excel時發生錯誤");
                msg = ex.Message;
            }
            return Json(new { fileGuid = handle, fileName = fileName, msg = msg });
        }

        /// <summary>
        /// 掃貨上車交接派件公司明細表
        /// </summary>
        /// <returns></returns>
        [UserAuthorize(Authority.ScanCargoDetails)]
        public ActionResult ScanCargoDetails()
        {
            ScanCargoDetailsViewModel vm = new ScanCargoDetailsViewModel();
            DateTime date = DateTime.Now;
            vm.sDate = $"{date.ToString("yyyy-MM-dd")} 00:00";
            vm.eDate = $"{date.ToString("yyyy-MM-dd")} 23:59";
            DataTable dt_DataType = _cclWorkService.GetPdtDataType();
            List<SelectListItem> dataTypeList = new List<SelectListItem>();
            foreach (DataRow item in dt_DataType.Rows)
            {
                dataTypeList.Add(new SelectListItem() { Text = item["DataType"].ToString(), Value = item["DataType"].ToString() });
            }
            vm.ddlDataTypeList = dataTypeList;

            DataTable dt_Trans = _cclWorkService.GetPdtTrans();
            List<SelectListItem> transList = new List<SelectListItem>();
            foreach (DataRow item in dt_Trans.Rows)
            {
                transList.Add(new SelectListItem() { Text = item["TransName"].ToString(), Value = item["TransNo"].ToString() });
            }
            vm.ddlTransList = transList;
            return View(vm);
        }

        /// <summary>
        /// 掃貨上車交接派件公司明細表-PDF
        /// </summary>
        /// <param name="vm"></param>
        /// <returns></returns>
        [UserAuthorize(Authority.ScanCargoDetails)]
        public ActionResult ScanCargoDetailsPdf(ScanCargoDetailsViewModel vm)
        {
            ResponseModel resopnseModel = new ResponseModel();
            DataTable dt = _cclWorkService.GetScanCargoDetailsPdf(vm.trans, vm.dataType, vm.sDate, vm.eDate);
            if (dt.Rows.Count > 0)
            {
                string dataDate = Convert.ToDateTime(vm.eDate).ToString("yyyy/MM/dd");
                byte[] content = _cclWorkService.GetPdf(dt, dataDate);
                return InlinePdf(content, "掃貨上車.pdf");
            }
            else
            {
                return Content("查無資料");
            }
        }

        /// <summary>
        /// 掃貨上車交接派件公司明細表-Excel
        /// </summary>
        /// <param name="vm"></param>
        /// <returns></returns>
        [UserAuthorize(Authority.ScanCargoDetails)]
        public ActionResult ScanCargoDetailsExcel(ScanCargoDetailsViewModel vm)
        {
            var handle = string.Empty;
            string dataDate = Convert.ToDateTime(vm.eDate).ToString("yyyy/MM/dd");
            string fileName = $"{dataDate}交接單統計表.xlsx";

            string msg = "";
            try
            {

                //取得資料
                IWorkbook workbook = _cclWorkService.GetScanCargoDetailsWorkbook(vm.trans, vm.dataType, vm.sDate, vm.eDate);
                handle = _downloads.Save(workbook);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "掃貨上車交接派件公司明細表-Excel時發生錯誤");
                msg = ex.Message;
            }
           
            return Json(new { fileGuid = handle, fileName = fileName, msg = msg });
        }
    }
}