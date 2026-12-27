using NLog;
using Service.Files;
using JETFTAX.Extensions;
using Service.EnumTax;
using Service.Models;
using Service.Services.ReconciliationInvoice;
using System;
using System.IO;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    /// <summary>
    /// 代收銷帳作業控制器。
    /// </summary>
    public class ReconciliationInvoiceController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileStorageService _storage;

        /// <summary>
        /// 代收銷帳作業服務。
        /// </summary>
        private readonly ReconciliationInvoiceService _reconciliationInvoiceService;

        /// <summary>
        /// 建立代收銷帳作業控制器。
        /// </summary>
        /// <param name="reconciliationService">代收銷帳作業服務。</param>
        /// <param name="storage">上傳檔案與範例檔案管理。</param>
        public ReconciliationInvoiceController(ReconciliationInvoiceService reconciliationInvoiceService, FileStorageService storage)
        {
            _storage = storage;
            _reconciliationInvoiceService = reconciliationInvoiceService;
        }

        /// <summary>
        /// Upload invoice page.
        /// </summary>
        /// <returns>Upload invoice view.</returns>
        [UserAuthorize(Authority.ReconciliationUploadInvoice)]
        public ActionResult UploadInvoice()
        {
            return View();
        }

        /// <summary>
        /// 上傳發票 Excel。
        /// </summary>
        /// <param name="file">Excel 檔案。</param>
        /// <returns>上傳結果。</returns>
        [HttpPost]
        [UserAuthorize(Authority.ReconciliationUploadInvoice)]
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
                if (!string.Equals(fileType, ".xlsx", StringComparison.OrdinalIgnoreCase))
                {
                    responseModel.status = Status.error;
                    responseModel.msg = "副檔名需為 xlsx";
                    return Json(responseModel);
                }

                var filePath = _storage.SaveUpload(file);

                responseModel = _reconciliationInvoiceService.UploadInvoices(filePath);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "上傳發票 Excel時發生錯誤");
                responseModel.status = Status.error;
                responseModel.msg = ex.Message;
            }

            return Json(responseModel);
        }

        /// <summary>
        /// 上傳發票 Excel 並刪除對應發票資料。
        /// </summary>
        /// <param name="file">Excel 檔案。</param>
        /// <returns>刪除結果。</returns>
        [HttpPost]
        [UserAuthorize(Authority.ReconciliationUploadInvoice)]
        public JsonResult Delete(IFormFile file)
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
                if (!string.Equals(fileType, ".xlsx", StringComparison.OrdinalIgnoreCase))
                {
                    responseModel.status = Status.error;
                    responseModel.msg = "副檔名需為 xlsx";
                    return Json(responseModel);
                }

                var fileName =
                    $"{Path.GetFileNameWithoutExtension(file.FileName)}_delete_" +
                    $"{DateTime.Now:yyyyMMddHHmmss}{Path.GetExtension(file.FileName)}";
                var filePath = _storage.SaveUpload(file, fileName);

                responseModel = _reconciliationInvoiceService.DeleteInvoices(filePath);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "上傳發票 Excel 並刪除對應發票資料時發生錯誤");
                responseModel.status = Status.error;
                responseModel.msg = ex.Message;
            }

            return Json(responseModel);
        }
    }
}
