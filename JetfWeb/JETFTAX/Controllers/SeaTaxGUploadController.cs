using NLog;
using Service.Files;
using JETFTAX.Extensions;
using Service.Models;
using Service.EnumTax;
using Service.Services.SeaTaxGUpload;
using System;
using System.Globalization;
using System.IO;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    /// <summary>
    /// G 類海運稅金資料上傳。
    /// </summary>
    public class SeaTaxGUploadController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileStorageService _storage;
        private readonly SeaTaxGUploadService _seaTaxGUploadService;

        /// <summary>
        /// 建立 G 類海運稅金資料上傳控制器。
        /// </summary>
        /// <param name="seaTaxGUploadService">G 類海運稅金資料上傳服務。</param>
        /// <param name="storage">上傳檔案與範例檔案管理。</param>
        public SeaTaxGUploadController(SeaTaxGUploadService seaTaxGUploadService, FileStorageService storage)
        {
            _storage = storage;
            _seaTaxGUploadService = seaTaxGUploadService;
        }

        /// <summary>
        /// G 類海運稅金資料上傳頁面。
        /// </summary>
        [UserAuthorize(Authority.UploadSeaTaxG)]
        public ActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// 上傳 G 類海運稅金 Excel。
        /// </summary>
        /// <param name="file">Excel 檔案。</param>
        /// <param name="date">資料日期。</param>
        /// <returns>處理結果。</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        [UserAuthorize(Authority.UploadSeaTaxG)]
        public JsonResult UploadFile(IFormFile file, string date)
        {
            try
            {
                DateTime uploadDate;
                if (!DateTime.TryParseExact(
                    date,
                    new[] { "yyyy-MM-dd", "yyyy/MM/dd", "yyyyMMdd" },
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out uploadDate))
                {
                    return Json(new ResponseModel("請選擇正確的日期"));
                }

                if (!file.HasContent())
                {
                    return Json(new ResponseModel("未選擇檔案"));
                }

                if (!string.Equals(
                    Path.GetExtension(file.FileName),
                    ".xlsx",
                    StringComparison.OrdinalIgnoreCase))
                {
                    return Json(new ResponseModel("副檔名需為 xlsx"));
                }

                // 保留原始上傳檔案，檔名加入時間避免同名檔案互相覆蓋。
                var savedFileName =
                    $"{Path.GetFileNameWithoutExtension(file.FileName)}_" +
                    $"{DateTime.Now:yyyyMMddHHmmssfff}.xlsx";
                var savedFilePath = _storage.SaveUpload(file, savedFileName);

                ResponseModel response;
                using (var fileStream = System.IO.File.OpenRead(savedFilePath))
                {
                    response = _seaTaxGUploadService.Upload(
                        uploadDate.ToString("yyyyMMdd"),
                        fileStream);
                }
                return Json(response);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "上傳 G 類海運稅金 Excel時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }
    }
}
