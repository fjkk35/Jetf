using NLog;
using Service.Files;
using JETFTAX.Extensions;
using Service.Models;
using Service.Services.ShipmentOutboundBatchImportRevoke;
using System;
using System.IO;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace JETFTAX.Controllers
{
    public class ShipmentOutboundBatchImportRevokeController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileStorageService _storage;
        private readonly ShipmentOutboundBatchImportRevokeService _service;

        public ShipmentOutboundBatchImportRevokeController(ShipmentOutboundBatchImportRevokeService service, FileStorageService storage)
        {
            _storage = storage;
            _service = service;
        }

        // GET: ShipmentOutboundBatchImportRevoke
        public ActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// 上傳貨件出庫取消批量資料
        /// </summary>
        [HttpPost]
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

                resopnseModel = _service.RevokeOutbound(filePath);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "上傳貨件出庫取消批量資料時發生錯誤");
                resopnseModel.status = Status.error;
                resopnseModel.msg = ex.Message;
            }

            return Json(resopnseModel);
        }
    }
}