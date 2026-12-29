using NLog;
using Service.Files;
using JETFTAX.Extensions;
using Service.Models;
using Service.Services;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace JETFTAX.Controllers
{
    public class ShenzhenController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileStorageService _storage;
        private readonly ICurrentUser _currentUser;
        private readonly ShenzhenService _shenzhenService;

        public ShenzhenController(ShenzhenService shenzhenService, ICurrentUser currentUser, FileStorageService storage)
        {
            _storage = storage;
            _currentUser = currentUser;
            _shenzhenService = shenzhenService;
        }

        // GET: Shenzhen
        public ActionResult Upload()
        {
            return View();
        }

        [HttpPost]
        public JsonResult Upload(IFormFile file)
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
                        resopnseModel = _shenzhenService.Upload(filePath, _currentUser.UserId);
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
                Logger.Error(ex, "ShenzhenController.Upload 發生錯誤");
                resopnseModel.status = Status.error;
                resopnseModel.msg = ex.Message;
            }

            return Json(resopnseModel);
        }
    }
}