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
    public class EtlMergeBagNoController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileStorageService _storage;
        private readonly ICurrentUser _currentUser;
        private readonly EtlMergeBagNoService _etlMergeBagNoService;

        public EtlMergeBagNoController(EtlMergeBagNoService etlMergeBagNoService, ICurrentUser currentUser, FileStorageService storage)
        {
            _storage = storage;
            _currentUser = currentUser;
            _etlMergeBagNoService = etlMergeBagNoService;
        }

        // GET: EtlMergeBagNo
        public ActionResult Upload()
        {
            return View();
        }

        /// <summary>
        /// 上傳空快併袋袋號資料
        /// </summary>
        /// <param name="file"></param>
        /// <param name="vm"></param>
        /// <returns></returns>
        [HttpPost]
        [UserAuthorize(Authority.UploadEtlMergeBagNo)]
        public JsonResult Upload(IFormFile file)
        {
            ResponseModel resopnseModel = new ResponseModel();
            try
            {
                string fileType, filePath;
                if (file.HasContent())
                {
                    fileType = Path.GetExtension(file.FileName);
                    if (fileType != ".csv")
                    {
                        resopnseModel.status = Status.error;
                        resopnseModel.msg = "副檔名需為csv";
                    }

                    if (resopnseModel.status != Status.error)
                    {
                        filePath = _storage.SaveUpload(file);
                        resopnseModel = _etlMergeBagNoService.Upload(filePath, _currentUser.UserId);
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
                Logger.Error(ex, "上傳空快併袋袋號資料時發生錯誤");
                resopnseModel.status = Status.error;
                resopnseModel.msg = ex.Message;
            }

            return Json(resopnseModel);
        }
    }
}