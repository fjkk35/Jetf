using NLog;
using Service.Files;
using JETFTAX.Extensions;
using Service.Models;
using Service.Services.Tact;
using Service.Services.Tact.Domain;
using Service.Services.AirMainComparison.Domain;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace JETFTAX.Controllers
{
    public class TactController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileDownloadService _downloads;
        private readonly TactService _tactService;

        public TactController(TactService tactService, FileDownloadService downloads)
        {
            _downloads = downloads;
            _tactService = tactService;
        }

        // GET: Tact
        public ActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// 登入 Tact 系統
        /// </summary>
        [HttpPost]
        public async Task<JsonResult> Login(TactLoginRequest request)
        {
            try
            {
                var result = await _tactService.LoginAsync(request);
                return Json(result);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "登入 Tact 系統時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 查詢 Tact 資料
        /// </summary>
        [HttpPost]
        public async Task<JsonResult> Query(TactQueryRequest request)
        {
            try
            {
                var result = await _tactService.QueryAsync(request);
                return Json(result);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "查詢 Tact 資料時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 匯出 Excel（分號查詢）
        /// </summary>
        [HttpPost]
        public async Task<JsonResult> ExportExcel(TactQueryRequest request)
        {
            try
            {
                var workbook = await _tactService.ExportExcel(request);

                string fileName = $"Tact查詢結果_{DateTime.Now:yyyyMMddHHmmss}.xlsx";

                var handle = _downloads.Save(workbook);

                return Json(new { fileGuid = handle, fileName = fileName, msg = "" });
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "匯出 Excel時發生錯誤");
                return Json(new ResponseModel($"匯出失敗：{ex.Message}"));
            }
        }

        /// <summary>
        /// 主號查詢匯出 Excel
        /// </summary>
        [HttpPost]
        public async Task<JsonResult> ExportMainExcel(TactMainQueryRequest request, IFormFile uploadFile)
        {
            try
            {
                AirMainUploadExcelData uploadData = null;
                if (uploadFile.HasContent())
                {
                    uploadData = _tactService.ReadMainUploadData(uploadFile.GetUploadStream());
                }

                var workbook = await _tactService.ExportMainExcel(request, uploadData);

                string fileName = $"Tact主號查詢結果_{DateTime.Now:yyyyMMddHHmmss}.xlsx";

                var handle = _downloads.Save(workbook);

                return Json(new { fileGuid = handle, fileName = fileName, msg = "" });
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "主號查詢匯出 Excel時發生錯誤");
                return Json(new ResponseModel($"匯出失敗：{ex.Message}"));
            }
        }

        /// <summary>
        /// 併袋號查詢
        /// </summary>
        [HttpPost]
        public async Task<JsonResult> QueryBag(TactBagQueryRequest request)
        {
            try
            {
                var result = await _tactService.QueryBagAsync(request);
                return Json(result);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "併袋號查詢時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 併袋號查詢匯出 Excel
        /// </summary>
        [HttpPost]
        public async Task<JsonResult> ExportBagExcel(TactBagQueryRequest request)
        {
            try
            {
                var workbook = await _tactService.ExportBagExcel(request);

                string fileName = $"Tact併袋號查詢結果_{DateTime.Now:yyyyMMddHHmmss}.xlsx";

                var handle = _downloads.Save(workbook);

                return Json(new { fileGuid = handle, fileName = fileName, msg = "" });
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "併袋號查詢匯出 Excel時發生錯誤");
                return Json(new ResponseModel($"匯出失敗：{ex.Message}"));
            }
        }
    }
}
