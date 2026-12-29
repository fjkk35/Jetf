using Service.Files;
using JETFTAX.Extensions;
using Service.EnumTax;
using Service.Models;
using Service.Services.ReconciliationTaxCustomerAdjustment;
using System;
using System.IO;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    /// <summary>
    /// 稅金客戶調整控制器。
    /// </summary>
    public sealed class ReconciliationTaxCustomerAdjustmentController : BaseController
    {
        private readonly FileStorageService _storage;
        private readonly ReconciliationTaxCustomerAdjustmentService _service;

        /// <summary>
        /// 建立稅金客戶調整控制器。
        /// </summary>
        /// <param name="service">稅金客戶調整服務。</param>
        /// <param name="storage">上傳檔案與範例檔案管理。</param>
        public ReconciliationTaxCustomerAdjustmentController(
            ReconciliationTaxCustomerAdjustmentService service,
            FileStorageService storage)
        {
            _storage = storage;
            _service = service;
        }

        /// <summary>
        /// 顯示稅金客戶調整頁面。
        /// </summary>
        /// <returns>頁面。</returns>
        [UserAuthorize(Authority.ReconciliationTaxCustomerAdjustment)]
        public ActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// 下載稅金客戶調整範例檔。
        /// </summary>
        /// <returns>Excel 範例檔。</returns>
        [HttpGet]
        [UserAuthorize(Authority.ReconciliationTaxCustomerAdjustment)]
        public ActionResult DownloadTemplate()
        {
            var fileBytes = _service.ExportTemplate();
            return fileBytes.ExcelDownload("稅金客戶調整_範例.xlsx");
        }

        /// <summary>
        /// 上傳稅金客戶調整 Excel 檔。
        /// </summary>
        /// <param name="file">Excel 檔案。</param>
        /// <returns>上傳結果。</returns>
        [HttpPost]
        [UserAuthorize(Authority.ReconciliationTaxCustomerAdjustment)]
        public JsonResult Upload(IFormFile file)
        {
            if (!file.HasContent())
            {
                return Json(new ResponseModel("請選擇上傳檔案。"));
            }

            if (!string.Equals(
                Path.GetExtension(file.FileName),
                ".xlsx",
                StringComparison.OrdinalIgnoreCase))
            {
                return Json(new ResponseModel("檔案格式必須為 .xlsx。"));
            }

            var filePath = _storage.SaveUpload(file);

            return Json(_service.Upload(filePath));
        }
    }
}
