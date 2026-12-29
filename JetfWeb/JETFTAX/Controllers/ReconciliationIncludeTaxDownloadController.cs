using NLog;
using Service.Files;
using Service.EnumTax;
using Service.Models;
using Service.Services.ReconciliationIncludeTaxDownload;
using Service.Services.ReconciliationIncludeTaxDownload.Domain;
using System;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    /// <summary>
    /// 包稅客戶明細下載控制器。
    /// </summary>
    public sealed class ReconciliationIncludeTaxDownloadController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileDownloadService _downloads;
        private readonly ReconciliationIncludeTaxDownloadService _service;

        /// <summary>
        /// 建立包稅客戶明細下載控制器。
        /// </summary>
        /// <param name="service">包稅客戶明細下載服務。</param>
        /// <param name="downloads">一次性下載服務。</param>
        public ReconciliationIncludeTaxDownloadController(
            ReconciliationIncludeTaxDownloadService service,
            FileDownloadService downloads)
        {
            _downloads = downloads;
            _service = service;
        }

        /// <summary>
        /// 顯示包稅客戶明細下載頁面。
        /// </summary>
        /// <returns>下載頁面。</returns>
        [UserAuthorize(Authority.ReconciliationIncludeTaxDownload)]
        public ActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// 取得包稅客戶匯出格式。
        /// </summary>
        /// <returns>格式清單。</returns>
        [HttpGet]
        [UserAuthorize(Authority.ReconciliationIncludeTaxDownload)]
        public JsonResult GetFormats()
        {
            try
            {
                return Json(new ResponseModel(_service.GetFormats()));
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "取得包稅客戶匯出格式時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 取得海運、空運客戶及客戶群組選項。
        /// </summary>
        /// <returns>客戶選擇資料。</returns>
        [HttpGet]
        [UserAuthorize(Authority.ReconciliationIncludeTaxDownload)]
        public JsonResult GetCustomerSelectionOptions()
        {
            try
            {
                return Json(
                    new ResponseModel(_service.GetCustomerSelectionOptions()));
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "取得海運、空運客戶及客戶群組選項時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 依條件產生包稅客戶明細 Excel。
        /// </summary>
        /// <param name="request">下載查詢條件。</param>
        /// <returns>一次性下載檔案識別資訊。</returns>
        [HttpPost]
        [UserAuthorize(Authority.ReconciliationIncludeTaxDownload)]
        public JsonResult ExportExcel(ReconciliationIncludeTaxDownloadRequest request)
        {
            try
            {
                var exportResult = _service.Export(request);
                var handle = _downloads.Save(exportResult.FileBytes);
                return Json(new
                {
                    fileGuid = handle,
                    fileName = exportResult.FileName,
                    msg = string.Empty
                });
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "依條件產生包稅客戶明細 Excel時發生錯誤");
                return Json(new
                {
                    fileGuid = string.Empty,
                    fileName = string.Empty,
                    msg = ex.Message
                });
            }
        }
    }
}
