using NLog;
using Service.Files;
using Service.EnumTax;
using Service.Models;
using Service.Services.DownloadIncludeTax;
using System;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    /// <summary>
    /// 稅金總表及明細表頁面控制器。
    /// </summary>
    public sealed class DownloadIncludeTaxController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileDownloadService _downloads;
        private readonly DownloadIncludeTaxService _service;

        /// <summary>
        /// 建立控制器。
        /// </summary>
        /// <param name="service">稅金總表匯出服務。</param>
        /// <param name="downloads">一次性下載服務。</param>
        public DownloadIncludeTaxController(DownloadIncludeTaxService service, FileDownloadService downloads)
        {
            _downloads = downloads;
            _service = service;
        }

        /// <summary>
        /// 顯示稅金總表及明細表頁面。
        /// </summary>
        /// <returns>頁面。</returns>
        [UserAuthorize(Authority.DownloadTaxReport)]
        public ActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// 匯出稅金總表及明細表 Excel。
        /// </summary>
        /// <param name="request">匯出條件。</param>
        /// <returns>下載資訊。</returns>
        [HttpPost]
        [UserAuthorize(Authority.DownloadTaxReport)]
        public JsonResult ExportExcel(DownloadIncludeTaxRequest request)
        {
            try
            {
                var result = _service.Export(request);
                var fileGuid = _downloads.Save(result.FileBytes);
                return Json(new
                {
                    fileGuid,
                    fileName = result.FileName,
                    msg = string.Empty
                });
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "匯出稅金總表及明細表 Excel時發生錯誤");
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
