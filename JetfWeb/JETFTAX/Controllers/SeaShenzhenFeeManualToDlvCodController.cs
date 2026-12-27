using NLog;
using Service.Files;
using JETFTAX.Extensions;
using Service.EnumTax;
using Service.Models;
using Service.Services.SeaShenzhenOriginal;
using Service.Services.SeaShenzhenOriginal.Domain;
using System;
using System.IO;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    /// <summary>
    /// 新遞金額人工調整控制器。
    /// </summary>
    public class SeaShenzhenFeeManualToDlvCodController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileStorageService _storage;
        private readonly SeaShenzhenFeeManualToDlvCodService _seaShenzhenFeeManualToDlvCodService;

        public SeaShenzhenFeeManualToDlvCodController(
            SeaShenzhenFeeManualToDlvCodService seaShenzhenFeeManualToDlvCodService,
            FileStorageService storage)
        {
            _storage = storage;
            _seaShenzhenFeeManualToDlvCodService = seaShenzhenFeeManualToDlvCodService;
        }

        [UserAuthorize(Authority.SeaShenzhenFeeManualToDlvCod)]
        public ActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// 依條件查詢人工調整資料。
        /// </summary>
        [HttpPost]
        [UserAuthorize(Authority.SeaShenzhenFeeManualToDlvCod)]
        public JsonResult SearchData(SeaShenzhenFeeManualToDlvCodQueryRequest request)
        {
            try
            {
                var result = _seaShenzhenFeeManualToDlvCodService.GetData(request);

                return Json(new
                {
                    Data = result.Data,
                    TotalCount = result.TotalCount
                });
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "依條件查詢人工調整資料時發生錯誤");
                return Json(new
                {
                    error = ex.Message
                });
            }
        }

        [HttpPost]
        [UserAuthorize(Authority.SeaShenzhenFeeManualToDlvCod)]
        public JsonResult Upload(IFormFile file)
        {
            var responseModel = new ResponseModel();
            try
            {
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

                responseModel = _seaShenzhenFeeManualToDlvCodService.Upload(filePath);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "SeaShenzhenFeeManualToDlvCodController.Upload 發生錯誤");
                responseModel.status = Status.error;
                responseModel.msg = ex.Message;
            }

            return Json(responseModel);
        }

        [HttpGet]
        [UserAuthorize(Authority.SeaShenzhenFeeManualToDlvCod)]
        public ActionResult DownloadTemplate()
        {
            var fileBytes = _seaShenzhenFeeManualToDlvCodService.ExportTemplate();
            return fileBytes.DownloadAttachment("新遞金額人工調整_範例.xlsx");
        }
    }
}
