using NLog;
using Service.Files;
using JETFTAX.Extensions;
using Service.EnumTax;
using Service.Models;
using Service.Services.ShipmentOutboundBatchImport;
using System;
using System.IO;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class ShipmentOutboundBatchImportController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileStorageService _storage;
        private readonly ShipmentOutboundBatchImportService _shipmentOutboundBatchImportService;

        public ShipmentOutboundBatchImportController(
            ShipmentOutboundBatchImportService shipmentOutboundBatchImportService,
            FileStorageService storage)
        {
            _storage = storage;
            _shipmentOutboundBatchImportService = shipmentOutboundBatchImportService;
        }

        // GET: ShipmentOutboundBatchImport
        [UserAuthorize(Authority.ShipmentOutboundBatchImport)]
        public ActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// 上傳貨件出庫批量資料
        /// </summary>
        /// <param name="file">上傳的檔案</param>
        /// <returns></returns>
        [HttpPost]
        [UserAuthorize(Authority.ShipmentOutboundBatchImport)]
        public JsonResult Upload(IFormFile file)
        {
            ResponseModel resopnseModel = new ResponseModel();
            try
            {
                if (!file.HasContent())
                {
                    resopnseModel.status = Status.error;
                    resopnseModel.msg = "未選擇檔案";
                    return Json(resopnseModel);
                }

                var fileType = Path.GetExtension(file.FileName);
                if (fileType != ".xlsx")
                {
                    resopnseModel.status = Status.error;
                    resopnseModel.msg = "副檔名需為 xlsx";
                    return Json(resopnseModel);
                }

                var filePath = _storage.SaveUpload(file);

                resopnseModel = _shipmentOutboundBatchImportService.UploadShipmentOutbound(filePath);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "上傳貨件出庫批量資料時發生錯誤");
                resopnseModel.status = Status.error;
                resopnseModel.msg = ex.Message;
            }

            return Json(resopnseModel);
        }
    }
}