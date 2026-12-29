using NLog;
using Service.Files;
using Service.EnumTax;
using Service.Services.SeaShenzhenOriginal;
using Service.Services.SeaShenzhenOriginal.Domain;
using System;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    /// <summary>
    /// 新遞物流代收檔下載控制器。
    /// </summary>
    public class SeaShenzhenFeeDownloadController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileDownloadService _downloads;
        private readonly SeaShenzhenFeeDownloadService _seaShenzhenFeeDownloadService;

        public SeaShenzhenFeeDownloadController(SeaShenzhenFeeDownloadService seaShenzhenFeeDownloadService, FileDownloadService downloads)
        {
            _downloads = downloads;
            _seaShenzhenFeeDownloadService = seaShenzhenFeeDownloadService;
        }

        [UserAuthorize(Authority.SeaShenzhenFeeDownload)]
        public ActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// 依資料日期產生物流代收檔 Excel、轉入尚未銷帳的到付款資料，並回傳暫存下載資訊。
        /// </summary>
        [HttpPost]
        [UserAuthorize(Authority.SeaShenzhenFeeDownload)]
        public JsonResult ExportExcel(SeaShenzhenFeeTransferRequest request)
        {
            try
            {
                var fileBytes = _seaShenzhenFeeDownloadService.ExportCollectibleExcel(request);
                var fileName = $"新遞物流代收檔_{request?.DataDate}.xlsx";

                var fileGuid = _downloads.Save(fileBytes);

                return Json(new
                {
                    fileGuid,
                    fileName,
                    msg = string.Empty
                });
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "依資料日期產生物流代收檔 Excel、轉入尚未銷帳的到付款資料時發生錯誤");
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
