using NLog;
using Service.Files;
using JETFTAX.Extensions;
using Service.EnumTax;
using Service.Models;
using Service.Services;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class ExportClearanceController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileStorageService _storage;
        private readonly ICurrentUser _currentUser;
        private readonly ExportClearanceService _exportClearanceService;

        public ExportClearanceController(ExportClearanceService exportClearanceService, ICurrentUser currentUser, FileStorageService storage)
        {
            _storage = storage;
            _currentUser = currentUser;
            _exportClearanceService = exportClearanceService;
        }

        /// <summary>
        /// 上傳空運出口航班及出入倉時間
        /// </summary>
        /// <returns></returns>
        //[UserAuthorize("1","3")]
        [UserAuthorize(Authority.UploadEtlExportFlight)]
        public ActionResult UploadExportFlight()
        {
            return View();
        }

        /// <summary>
        ///  上傳空運出口航班及出入倉時間
        /// </summary>
        /// <param name="file"></param>
        /// <param name="vm"></param>
        /// <returns></returns>
        [HttpPost]
        [UserAuthorize(Authority.UploadEtlExportFlight)]
        public JsonResult UploadExportFlight(IFormFile file)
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
                        resopnseModel = _exportClearanceService.UploadExportFlight(filePath, _currentUser.UserId);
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
                Logger.Error(ex, "上傳空運出口航班及出入倉時間時發生錯誤");
                resopnseModel.status = Status.error;
                resopnseModel.msg = ex.Message;
            }

            return Json(resopnseModel);
        }
    }
}