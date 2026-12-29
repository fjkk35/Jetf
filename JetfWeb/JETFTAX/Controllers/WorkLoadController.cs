using NLog;
using Service.Files;
using JETFTAX.Extensions;
using JETFTAX.Models;
using JETFTAX.Models.WorkLoad;
using NPOI.SS.UserModel;
using Service.EnumTax;
using Service.Models;
using Service.Services;
using Service.Services.WorkLoad;
using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class WorkLoadController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileDownloadService _downloads;
        private readonly FileStorageService _storage;
        private readonly ICurrentUser _currentUser;
        private readonly WorkLoadService _workLoadService;

        public WorkLoadController(
            WorkLoadService workLoadService,
            ICurrentUser currentUser,
            FileDownloadService downloads,
            FileStorageService storage)
        {
            _downloads = downloads;
            _storage = storage;
            _currentUser = currentUser;
            _workLoadService = workLoadService;
        }


        /// <summary>
        /// 海空快通關狀態彙總表
        /// </summary>
        /// <returns></returns>
        //[UserAuthorize("1", "2", "3", "4", "6")]
        [UserAuthorize(Authority.ClearanceStatusReport)]
        public ActionResult CCStatusReport()
        {
            List<SelectListItem> sourceList = new List<SelectListItem>();
            sourceList.Add(new SelectListItem() { Text = "海運", Value = "SEA" });
            sourceList.Add(new SelectListItem() { Text = "空運", Value = "ETL" });

            CCStatusReportViewModel vm = new CCStatusReportViewModel()
            {
                sDate = DateTime.Now.ToString("yyyy-MM-dd"),
                eDate = DateTime.Now.ToString("yyyy-MM-dd"),
                ddlSourceList = sourceList
            };

            return View(vm);
        }

        /// <summary>
        /// 海快通關狀態彙總表-Excel
        /// </summary>
        /// <param name="vm"></param>
        /// <returns></returns>
        //[UserAuthorize("1", "2", "3", "4", "6")]
        [UserAuthorize(Authority.ClearanceStatusReport)]
        public ActionResult CCStatusReportExcel(CCStatusReportViewModel vm)
        {

            string fileName = "";
            string sDate = Convert.ToDateTime(vm.sDate).ToString("yyyyMMdd");
            string eDate = Convert.ToDateTime(vm.eDate).ToString("yyyyMMdd");
            var handle = string.Empty;
            string msg = "";
            IWorkbook workbook;
            try
            {
                if (vm.source == "SEA")
                {
                    workbook = _workLoadService.GetCCStatusSetReportWorkbook(vm.source, sDate, eDate);
                    fileName = $"{sDate}~{eDate}-海快通關狀態彙總表.xlsx";
                }
                else
                {
                    workbook = _workLoadService.GetCCStatusEtlReportWorkbook(vm.source, sDate, eDate);
                    fileName = $"{sDate}~{eDate}-空快通關狀態彙總表.xlsx";
                }

                handle = _downloads.Save(workbook);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "海快通關狀態彙總表-Excel時發生錯誤");
                msg = ex.Message;
            }

            return Json(new { fileGuid = handle, fileName = fileName, msg = msg });
        }


        /// <summary>
        /// 上傳空快錯單袋號
        /// </summary>
        /// <returns></returns>
        //[UserAuthorize("1", "2", "3", "4", "6")]
        [UserAuthorize(Authority.UploadEtlErrorBagNo)]
        public ActionResult UploadFileEtlBagNo()
        {
            return View();
        }

        /// <summary>
        /// 上傳空快錯單袋號
        /// </summary>
        /// <param name="file"></param>
        /// <returns></returns>
        [HttpPost]
        //[UserAuthorize("1", "2", "3", "4", "6")]
        [UserAuthorize(Authority.UploadEtlErrorBagNo)]
        public JsonResult UploadFileEtlBagNo(IFormFile file)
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
                        resopnseModel = _workLoadService.UploadFileEtlBagNo(filePath, _currentUser.UserId);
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
                Logger.Error(ex, "上傳空快錯單袋號時發生錯誤");
                resopnseModel.status = Status.error;
                resopnseModel.msg = ex.Message;
            }

            return Json(resopnseModel);
        }

        /// <summary>
        /// 上傳空快錯單-上傳檔案-下載Excel
        /// </summary>
        /// <param name="upload_time"></param>
        /// <param name="upload_ope"></param>
        /// <returns></returns>
        //[UserAuthorize("1", "2", "3", "4", "6")]
        [UserAuthorize(Authority.UploadEtlErrorBagNo)]
        public ActionResult EtlBagNoExcel(string upload_time, string upload_ope)
        {
            string fileName = "";
            var handle = string.Empty;
            string msg = "";
            IWorkbook workbook;
            try
            {
                workbook = _workLoadService.GetEtlBagNoWorkbook(upload_time, upload_ope);
                fileName = $"空快錯單袋號.xlsx";
                handle = _downloads.Save(workbook);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "上傳空快錯單-上傳檔案-下載Excel時發生錯誤");
                msg = ex.Message;
            }

            return Json(new { fileGuid = handle, fileName = fileName, msg = msg });
        }

        /// <summary>
        /// 上傳海快錯單
        /// </summary>
        /// <returns></returns>
        //[UserAuthorize("1", "2", "3", "4", "6")]
        [UserAuthorize(Authority.UploadSeaErrorBagNo)]
        public ActionResult UploadFileSeaBagNo()
        {
            UploadFileSeaBagNoViewModel vm = new UploadFileSeaBagNoViewModel();
            vm.DataDate = DateTime.Now.ToString("yyyy-MM-dd");
            return View(vm);
        }

        /// <summary>
        /// 上傳海快錯單-上傳檔案
        /// </summary>
        /// <param name="file"></param>
        /// <param name="vm"></param>
        /// <returns></returns>
        [HttpPost]
        //[UserAuthorize("1", "2", "3", "4", "6")]
        [UserAuthorize(Authority.UploadSeaErrorBagNo)]
        public JsonResult UploadFileSeaBagNo(IFormFile file, UploadFileSeaBagNoViewModel vm)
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
                        resopnseModel = _workLoadService.UploadFileSeaBagNo(filePath, vm.DataDate, _currentUser.UserId);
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
                Logger.Error(ex, "上傳海快錯單-上傳檔案時發生錯誤");
                resopnseModel.status = Status.error;
                resopnseModel.msg = ex.Message;
            }

            return Json(resopnseModel);
        }

        /// <summary>
        /// 上傳海快艙單號碼
        /// </summary>
        /// <returns></returns>
        //[UserAuthorize("1", "2", "3", "4", "6")]
        [UserAuthorize(Authority.UploadSeaManifest)]
        public ActionResult UploadFileSeaManifest()
        {
            UploadFileSeaManifestViewModel vm = new UploadFileSeaManifestViewModel();
            vm.DataDate = DateTime.Now.ToString("yyyy-MM-dd");
            return View(vm);
        }

        /// <summary>
        /// 上傳海快艙單號碼-上傳檔案
        /// </summary>
        /// <param name="file"></param>
        /// <param name="vm"></param>
        /// <returns></returns>
        [HttpPost]
        //[UserAuthorize("1", "2", "3", "4", "6")]
        [UserAuthorize(Authority.UploadSeaManifest)]
        public JsonResult UploadFileSeaManifest(IFormFile file, UploadFileSeaManifestViewModel vm)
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
                        resopnseModel = _workLoadService.UploadFileSeaManifest(filePath, vm.DataDate, _currentUser.UserId);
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
                Logger.Error(ex, "上傳海快艙單號碼-上傳檔案時發生錯誤");
                resopnseModel.status = Status.error;
                resopnseModel.msg = ex.Message;
            }

            return Json(resopnseModel);
        }

        /// <summary>
        /// 海快錯單作業
        /// </summary>
        /// <returns></returns>
        //[UserAuthorize("1", "2", "3", "4", "6")]
        [UserAuthorize(Authority.SeaErrorWorkLoad)]
        public ActionResult SeaBagNoWork()
        {
            List<SelectListItem> sourceList = new List<SelectListItem>();
            sourceList.Add(new SelectListItem() { Text = "日期", Value = "日期" });
            sourceList.Add(new SelectListItem() { Text = "上傳時間", Value = "上傳時間" });

            SeaBagNoWorkViewModel vm = new SeaBagNoWorkViewModel()
            {
                sDate = DateTime.Now.ToString("yyyy-MM-dd") + " 00:00",
                eDate = DateTime.Now.ToString("yyyy-MM-dd") + " 23:59",
                ddlSourceList = sourceList
            };
            return View(vm);
        }

        /// <summary>
        /// 海快錯單作業-Excel
        /// </summary>
        /// <param name="vm"></param>
        /// <returns></returns>
        //[UserAuthorize("1", "2", "3", "4", "6")]
        [UserAuthorize(Authority.SeaErrorWorkLoad)]
        public ActionResult SeaBagNoWorkExcel(SeaBagNoWorkViewModel vm)
        {
            string fileName = "";
            string sDate;
            string eDate;
            string source = vm.source;
            if (source == "日期")
            {
                sDate = Convert.ToDateTime(vm.sDate).ToString("yyyyMMdd");
                eDate = Convert.ToDateTime(vm.eDate).ToString("yyyyMMdd");
            }
            else
            {
                sDate = vm.sDate + " :00";
                eDate = vm.eDate + " :59";
            }
            var handle = string.Empty;
            string msg = "";
            IWorkbook workbook;
            try
            {
                workbook = _workLoadService.GetSeaBagNoWorkWorkbook(source, sDate, eDate);
                if (workbook.NumberOfSheets == 0)
                {
                    workbook.CreateSheet("工作表1");
                }
                fileName = $"{sDate}~{eDate}-海快錯單作業.xlsx";
                handle = _downloads.Save(workbook);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "海快錯單作業-Excel時發生錯誤");
                msg = ex.Message;
            }

            return Json(new { fileGuid = handle, fileName = fileName, msg = msg });
        }

        /// <summary>
        /// 海快錯單作業-Excel-預委任
        /// </summary>
        /// <param name="vm"></param>
        /// <returns></returns>
        //[UserAuthorize("1", "2", "3", "4", "6")]
        [UserAuthorize(Authority.SeaErrorWorkLoad)]
        public ActionResult SeaBagNoWorkAppointExcel(SeaBagNoWorkViewModel vm)
        {
            string fileName = "";
            string sDate;
            string eDate;
            string source = vm.source;
            if (source == "日期")
            {
                sDate = Convert.ToDateTime(vm.sDate).ToString("yyyyMMdd");
                eDate = Convert.ToDateTime(vm.eDate).ToString("yyyyMMdd");
            }
            else
            {
                sDate = vm.sDate + " :00";
                eDate = vm.eDate + " :59";
            }
            var handle = string.Empty;
            string msg = "";
            IWorkbook workbook;
            try
            {
                workbook = _workLoadService.GetSeaBagNoWorkAppointWorkbook(source, sDate, eDate);
                if (workbook.NumberOfSheets == 0)
                {
                    workbook.CreateSheet("工作表1");
                }
                fileName = $"{sDate}~{eDate}-海快預委任.xlsx";
                handle = _downloads.Save(workbook);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "海快錯單作業-Excel-預委任時發生錯誤");
                msg = ex.Message;
            }

            return Json(new { fileGuid = handle, fileName = fileName, msg = msg });
        }

        /// <summary>
        /// 海快錯單作業-Excel-具結
        /// </summary>
        /// <param name="vm"></param>
        /// <returns></returns>
        //[UserAuthorize("1", "2", "3", "4", "6")]
        [UserAuthorize(Authority.SeaErrorWorkLoad)]
        public ActionResult SeaBagNoWorkBindOverExcel(SeaBagNoWorkViewModel vm)
        {
            string fileName = "";
            string sDate;
            string eDate;
            string source = vm.source;
            if (source == "日期")
            {
                sDate = Convert.ToDateTime(vm.sDate).ToString("yyyyMMdd");
                eDate = Convert.ToDateTime(vm.eDate).ToString("yyyyMMdd");
            }
            else
            {
                sDate = vm.sDate + " :00";
                eDate = vm.eDate + " :59";
            }

            var handle = string.Empty;
            string msg = "";
            IWorkbook workbook;
            try
            {
                workbook = _workLoadService.GetSeaBagNoWorkBindOverWorkbook(source, sDate, eDate);
                if (workbook.NumberOfSheets == 0)
                {
                    workbook.CreateSheet("工作表1");
                }
                fileName = $"{sDate}~{eDate}-海快具結.xlsx";
                handle = _downloads.Save(workbook);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "海快錯單作業-Excel-具結時發生錯誤");
                msg = ex.Message;
            }
            return Json(new { fileGuid = handle, fileName = fileName, msg = msg });
        }
    }
}
