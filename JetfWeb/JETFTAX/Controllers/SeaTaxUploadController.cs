using NLog;
using Service.Files;
using JETFTAX.Extensions;
using Service.EnumTax;
using Service.Models;
using Service.Services;
using Service.Services.SeaTaxUpload;
using System;
using System.IO;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class SeaTaxUploadController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileStorageService _storage;
        private readonly ICurrentUser _currentUser;
        private readonly DropDownListService _dropDownListService;
        private readonly SeaTaxUploadService _seaTaxUploadService;

        public SeaTaxUploadController(
            DropDownListService dropDownListService,
            SeaTaxUploadService seaTaxUploadService,
            ICurrentUser currentUser,
            FileStorageService storage)
        {
            _storage = storage;
            _currentUser = currentUser;
            _dropDownListService = dropDownListService;
            _seaTaxUploadService = seaTaxUploadService;
        }

        /// <summary>
        /// 海運稅金資料上傳(新)。
        /// </summary>
        [UserAuthorize(Authority.UploadSeaTax)]
        public ActionResult Index()
        {
            return View();
        }

        [HttpGet]
        [UserAuthorize(Authority.UploadSeaTax, Authority.DownloadSeaTax)]
        public JsonResult GetSeaTaxTypeList()
        {
            var list = _dropDownListService.GetSeaTaxTypeList().ToSelectListItems();
            return Json(list);
        }

        /// <summary>
        /// 海運稅金資料上傳(新)-檔案。
        /// </summary>
        [UserAuthorize(Authority.UploadSeaTax)]
        public JsonResult UploadFile(IFormFile file, string date, SeaTaxType? taxType)
        {
            var responseModel = new ResponseModel();

            try
            {
                if (string.IsNullOrWhiteSpace(date))
                {
                    responseModel.status = Status.error;
                    responseModel.msg = "請選擇日期";
                    return Json(responseModel);
                }

                if (!taxType.HasValue)
                {
                    responseModel.status = Status.error;
                    responseModel.msg = "請選擇稅金類型";
                    return Json(responseModel);
                }

                var uploadDate = Convert.ToDateTime(date).ToString("yyyyMMdd");
                if (!file.HasContent())
                {
                    responseModel.status = Status.error;
                    responseModel.msg = "未選擇檔案";
                    return Json(responseModel);
                }

                var fileType = Path.GetExtension(file.FileName);
                responseModel = _seaTaxUploadService.ValidateFile(file.FileName, fileType, taxType.Value, uploadDate);
                if (responseModel.status == Status.error)
                {
                    return Json(responseModel);
                }

                var filePath = _storage.SaveUpload(file);

                responseModel = _seaTaxUploadService.UploadFile(uploadDate, filePath, taxType.Value, _currentUser.UserId);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "海運稅金資料上傳時發生錯誤");
                responseModel.status = Status.error;
                responseModel.msg = ex.Message;
            }

            return Json(responseModel);
        }
    }
}
