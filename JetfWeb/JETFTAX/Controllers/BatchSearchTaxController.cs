using NLog;
using Service.Files;
using Service.EnumTax;
using Service.Models;
using Service.Services.BatchSearchTax;
using Service.Services.BatchSearchTax.Domain;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class BatchSearchTaxController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileDownloadService _downloads;
        private readonly BatchSearchTaxService _batchSearchTaxService;

        public BatchSearchTaxController(BatchSearchTaxService batchSearchTaxService, FileDownloadService downloads)
        {
            _downloads = downloads;
            _batchSearchTaxService = batchSearchTaxService;
        }

        // GET: BatchSearchTax
        public ActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// 匯出 Excel
        /// </summary>
        [HttpPost]
        [UserAuthorize(Authority.BatchSearchTax)]
        public JsonResult ExportExcel(BatchSearchTaxRequest request)
        {
            try
            {
                var workbook = _batchSearchTaxService.ExportExcel(request);

                string fileName = $"批量稅金查詢_{DateTime.Now:yyyyMMddHHmmss}.xlsx";

                var handle = _downloads.Save(workbook);

                return Json(new { fileGuid = handle, fileName = fileName, msg = "" });
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "匯出 Excel時發生錯誤");
                return Json(new ResponseModel($"匯出失敗：{ex.Message}"));
            }
        }
    }
}