using NLog;
using Service.Files;
using JETFTAX.Extensions;
using Service.EnumTax;
using Service.Services.CoupangReportForm;
using System;
using System.IO;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class CoupangReportFormController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileDownloadService _downloads;
        private readonly FileStorageService _storage;
        private readonly CoupangReportFormService _coupangReportFormService;

        public CoupangReportFormController(
            CoupangReportFormService coupangReportFormService,
            FileDownloadService downloads,
            FileStorageService storage)
        {
            _downloads = downloads;
            _storage = storage;
            _coupangReportFormService = coupangReportFormService;
        }

        [UserAuthorize(Authority.CoupangReportForm)]
        public ActionResult Index()
        {
            return View();
        }

        [HttpPost]
        [UserAuthorize(Authority.CoupangReportForm)]
        public JsonResult Upload(IFormFile file)
        {
            var handle = string.Empty;
            var fileName = string.Empty;
            var msg = string.Empty;

            try
            {
                // 前端只接受 xlsx，後端再做一次基本檔案驗證，避免非 Excel 檔進入 NPOI 處理。
                if (!file.HasContent())
                {
                    msg = "未選擇檔案";
                }
                else if (!string.Equals(Path.GetExtension(file.FileName), ".xlsx", StringComparison.OrdinalIgnoreCase))
                {
                    msg = "副檔名需為xlsx";
                }
                else
                {
                    fileName = Path.GetFileName(file.FileName);
                    var filePath = _storage.SaveUpload(file);

                    // Service 直接以原 workbook 補值，Controller 只負責暫存結果供既有 DownloadFile 下載。
                    var workbook = _coupangReportFormService.BuildWorkbook(filePath);
                    handle = _downloads.Save(workbook);
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "CoupangReportFormController.Upload 發生錯誤");
                msg = ex.Message;
                fileName = string.Empty;
            }

            return Json(new { fileGuid = handle, fileName = fileName, msg = msg });
        }
    }
}
