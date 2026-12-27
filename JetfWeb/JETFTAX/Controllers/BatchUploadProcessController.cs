using NLog;
using Service.Files;
using JETFTAX.Extensions;
using JETFTAX.Models.BatchUploadProcess;
using Service.EnumTax;
using Service.Models;
using Service.Services;
using Service.Services.BatchUploadProcess;
using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class BatchUploadProcessController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileStorageService _storage;
        private readonly ICurrentUser _currentUser;
        private readonly BatchUploadProcessService _batchUploadProcessService;

        public BatchUploadProcessController(
            BatchUploadProcessService batchUploadProcessService,
            ICurrentUser currentUser,
            FileStorageService storage)
        {
            _storage = storage;
            _currentUser = currentUser;
            _batchUploadProcessService = batchUploadProcessService;
        }

        [UserAuthorize(Authority.BatchUploadProcess)]
        public ActionResult Index()
        {
            var vm = new BatchUploadProcessViewModel();

            List<SelectListItem> list = new List<SelectListItem>();
            list.Add(new SelectListItem() { Text = "處置說明", Value = "1" });
            list.Add(new SelectListItem() { Text = "已結案", Value = "2" });
            vm.ProcessTypeList = list;

            return View(vm);
        }

        /// <summary>
        /// 處置說明批次上傳-檔案
        /// </summary>
        /// <param name="file"></param>
        /// <param name="vm"></param>
        /// <returns></returns>
        [UserAuthorize(Authority.BatchUploadProcess)]
        public JsonResult Upload(BatchUploadProcessViewModel vm, IFormFile file)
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
                        resopnseModel = _batchUploadProcessService.BatchUploadProcess(vm.Status,filePath, Path.GetFileName(filePath), _currentUser.UserId);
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
                Logger.Error(ex, "處置說明批次上傳-檔案時發生錯誤");
                resopnseModel.status = Status.error;
                resopnseModel.msg = ex.Message;
            }

            return Json(resopnseModel);
        }

    }
}