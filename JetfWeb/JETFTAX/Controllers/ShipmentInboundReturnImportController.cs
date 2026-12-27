using NLog;
using Service.Files;
using JETFTAX.Extensions;
using Service.EnumTax;
using Service.Models;
using Service.Services.ShipmentInboundReturnImport;
using System;
using System.IO;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class ShipmentInboundReturnImportController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileStorageService _storage;
        private readonly ShipmentInboundReturnImportService _shipmentInboundReturnImportService;

        public ShipmentInboundReturnImportController(
            ShipmentInboundReturnImportService shipmentInboundReturnImportService,
            FileStorageService storage)
        {
            _storage = storage;
            _shipmentInboundReturnImportService = shipmentInboundReturnImportService;
        }

        [UserAuthorize(Authority.ShipmentInboundBatchImport)]
        public ActionResult Index()
        {
            return View();
        }

        [HttpPost]
        [UserAuthorize(Authority.ShipmentInboundBatchImport)]
        public JsonResult Upload(IFormFile file, string dataType)
        {
            ResponseModel resopnseModel = new ResponseModel();
            string filePath = null;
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

                filePath = _storage.SaveUpload(file);

                resopnseModel = _shipmentInboundReturnImportService.UploadShipmentInbound(filePath, dataType);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "ShipmentInboundReturnImportController.Upload 發生錯誤");
                resopnseModel.status = Status.error;
                resopnseModel.msg = ex.Message;
            }
            finally
            {
                _storage.DeleteUpload(filePath);
            }

            return Json(resopnseModel);
        }
    }
}