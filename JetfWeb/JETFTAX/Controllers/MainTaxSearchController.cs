using NLog;
using Service.Files;
using Service.EnumTax;
using Service.Models;
using Service.Services.MainTaxSearch;
using Service.Services.MainTaxSearch.Domain;
using System;
using System.IO;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class MainTaxSearchController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileDownloadService _downloads;
        private readonly MainTaxSearchService _mainTaxSearchService;

        public MainTaxSearchController(MainTaxSearchService mainTaxSearchService, FileDownloadService downloads)
        {
            _downloads = downloads;
            _mainTaxSearchService = mainTaxSearchService;
        }

        // GET: MainTaxSearch
        [UserAuthorize(Authority.MainTaxSearch)]
        public ActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// 匯出 Excel
        /// </summary>
        [HttpPost]
        [UserAuthorize(Authority.MainTaxSearch)]
        public JsonResult ExportExcel(MainTaxSearchRequest request)
        {
            try
            {
                var workbook = _mainTaxSearchService.ExportExcel(request);

                string fileName = $"主號稅金查詢_{DateTime.Now:yyyyMMddHHmmss}.xlsx";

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