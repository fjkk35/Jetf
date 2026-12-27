using NLog;
using Service.Files;
using JETFTAX.Extensions;
using Service.EnumTax;
using Service.Models;
using Service.Services.SeaShenzhenOriginal;
using System;
using System.IO;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class SeaShenzhenOriginalController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileStorageService _storage;
        private readonly SeaShenzhenOriginalService _seaShenzhenOriginalService;

        public SeaShenzhenOriginalController(SeaShenzhenOriginalService seaShenzhenOriginalService, FileStorageService storage)
        {
            _storage = storage;
            _seaShenzhenOriginalService = seaShenzhenOriginalService;
        }

        /// <summary>
        /// 上傳託運資料。
        /// </summary>
        [UserAuthorize(Authority.SeaShenzhenOriginalUpload)]
        public ActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// 上傳託運資料，報關行依 Excel 每列的報關行欄位寫入。
        /// </summary>
        [HttpPost]
        [UserAuthorize(Authority.SeaShenzhenOriginalUpload)]
        public JsonResult Upload(IFormFile file, string dataDate)
        {
            var responseModel = new ResponseModel();
            try
            {
                DateTime dataDateValue;
                if (string.IsNullOrWhiteSpace(dataDate) || !DateTime.TryParse(dataDate, out dataDateValue))
                {
                    responseModel.status = Status.error;
                    responseModel.msg = "請選擇資料日期";
                    return Json(responseModel);
                }

                if (!file.HasContent())
                {
                    responseModel.status = Status.error;
                    responseModel.msg = "未選擇檔案";
                    return Json(responseModel);
                }

                var fileType = Path.GetExtension(file.FileName);
                if (fileType != ".xlsx")
                {
                    responseModel.status = Status.error;
                    responseModel.msg = "副檔名需為 xlsx";
                    return Json(responseModel);
                }

                var filePath = _storage.SaveUpload(file);

                responseModel = _seaShenzhenOriginalService.Upload(filePath, dataDateValue);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "上傳託運資料時發生錯誤");
                responseModel.status = Status.error;
                responseModel.msg = ex.Message;
            }

            return Json(responseModel);
        }

        /// <summary>
        /// 下載上傳託運資料範例。
        /// </summary>
        [HttpGet]
        [UserAuthorize(Authority.SeaShenzhenOriginalUpload)]
        public ActionResult DownloadTemplate()
        {
            var fileBytes = _seaShenzhenOriginalService.ExportTemplate();
            return fileBytes.DownloadAttachment("新遞託運資料_範例.xlsx");
        }
    }
}
