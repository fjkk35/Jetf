using NLog;
using Service.Files;
using JETFTAX.Extensions;
using Service.EnumTax;
using Service.Models;
using Service.Services.ShipmentInboundWarehouseCodImport;
using System;
using System.IO;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    /// <summary>
    /// 倉庫代收上傳控制器。
    /// </summary>
    public sealed class ShipmentInboundWarehouseCodImportController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileStorageService _storage;
        private readonly ShipmentInboundWarehouseCodImportService _service;

        /// <summary>
        /// 建立倉庫代收上傳控制器。
        /// </summary>
        /// <param name="service">倉庫代收上傳服務。</param>
        /// <param name="storage">上傳檔案與範例檔案管理。</param>
        public ShipmentInboundWarehouseCodImportController(
            ShipmentInboundWarehouseCodImportService service,
            FileStorageService storage)
        {
            _storage = storage;
            _service = service;
        }

        /// <summary>
        /// 倉庫代收上傳頁面。
        /// </summary>
        /// <returns>頁面。</returns>
        [UserAuthorize(Authority.ShipmentInboundWarehouseCodImport)]
        public ActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// 下載倉庫代收上傳 Excel 範例。
        /// </summary>
        /// <returns>Excel 範例檔案。</returns>
        [HttpGet]
        [UserAuthorize(Authority.ShipmentInboundWarehouseCodImport)]
        public ActionResult DownloadExample()
        {
            return _service.CreateExample().ExcelDownload("倉庫代收上傳_範例.xlsx");
        }

        /// <summary>
        /// 保存並處理倉庫代收 Excel 檔案。
        /// </summary>
        /// <param name="file">xlsx 檔案。</param>
        /// <returns>上傳結果。</returns>
        [HttpPost]
        [UserAuthorize(Authority.ShipmentInboundWarehouseCodImport)]
        public JsonResult Upload(IFormFile file)
        {
            var response = new ResponseModel();
            try
            {
                if (!file.HasContent())
                {
                    return Json(new ResponseModel("未選擇檔案"));
                }

                var extension = Path.GetExtension(file.FileName);
                if (!string.Equals(extension, ".xlsx", StringComparison.OrdinalIgnoreCase))
                {
                    return Json(new ResponseModel("副檔名需為 xlsx"));
                }

                var originalName = Path.GetFileNameWithoutExtension(file.FileName);
                var fileName = $"{originalName}_{DateTime.Now:yyyyMMddHHmmssfff}.xlsx";
                var filePath = _storage.SaveUpload(file, fileName);

                response = _service.Upload(filePath);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "保存並處理倉庫代收 Excel 檔案時發生錯誤");
                response.IsSuccess = false;
                response.status = Status.error;
                response.msg = ex.Message;
            }

            return Json(response);
        }
    }
}
