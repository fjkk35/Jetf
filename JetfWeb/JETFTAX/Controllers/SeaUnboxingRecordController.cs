using Service.Files;
using JETFTAX.Extensions;
using Service.EnumTax;
using Service.Models;
using Service.Services;
using Service.Services.SeaUnboxingRecord;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class SeaUnboxingRecordController : Controller
    {
        private readonly FileStorageService _storage;
        private readonly ICurrentUser _currentUser;
        private readonly SeaUnboxingRecordService _seaUnboxingRecordService;

        public SeaUnboxingRecordController(
            SeaUnboxingRecordService seaUnboxingRecordService,
            ICurrentUser currentUser,
            FileStorageService storage)
        {
            _storage = storage;
            _currentUser = currentUser;
            _seaUnboxingRecordService = seaUnboxingRecordService;
        }

        [UserAuthorize(Authority.SeaUnboxingRecord)]
        public ActionResult Index()
        {
            return View();
        }

        [HttpPost]
        [UserAuthorize(Authority.SeaUnboxingRecord)]
        public JsonResult Upload(HttpPostedFileBase file)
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
                        resopnseModel = _seaUnboxingRecordService.Upload(filePath, _currentUser.UserId);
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
                resopnseModel.status = Status.error;
                resopnseModel.msg = ex.Message;
            }

            return Json(resopnseModel, JsonRequestBehavior.AllowGet);
        }
    }
}