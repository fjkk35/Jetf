using NLog;
using Service.Files;
using JETFTAX.Extensions;
using Service.Models;
using Service.Services.Ftz;
using Service.Services.Ftz.Domain;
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
    public class FtzController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileDownloadService _downloads;
        private readonly FtzService _ftzService;

        public FtzController(FtzService ftzService, FileDownloadService downloads)
        {
            _downloads = downloads;
            _ftzService = ftzService;
        }

        // GET: Ftz
        public ActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// 登入 Ftz 系統
        /// </summary>
        [HttpPost]
        public async Task<JsonResult> Login(FtzLoginRequest request)
        {
            try
            {
                var result = await _ftzService.LoginAsync(request);
                return Json(result);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "登入 Ftz 系統時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 查詢 Ftz 資料
        /// </summary>
        [HttpPost]
        public async Task<JsonResult> Query(FtzQueryRequest request)
        {
            try
            {
                var result = await _ftzService.QueryAsync(request);
                return Json(result);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "查詢 Ftz 資料時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 併袋號查詢
        /// </summary>
        [HttpPost]
        public async Task<JsonResult> QueryBag(FtzBagQueryRequest request)
        {
            try
            {
                var result = await _ftzService.QueryBagAsync(request);
                return Json(result);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "併袋號查詢時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 匯出 Excel
        /// </summary>
        [HttpPost]
        public async Task<JsonResult> ExportExcel(FtzQueryRequest request)
        {
            try
            {
                var workbook = await _ftzService.ExportExcel(request);

                string fileName = $"Ftz查詢結果_{DateTime.Now:yyyyMMddHHmmss}.xlsx";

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
        public async Task<JsonResult> ExportMainExcel(FtzMainQueryRequest request, IFormFile uploadFile)
        {
            try
            {
                AirMainUploadExcelData uploadData = null;

                if (uploadFile.HasContent())
                {
                    uploadData = _ftzService.ReadMainUploadData(uploadFile.GetUploadStream());
                }

                var workbook = await _ftzService.ExportMainExcel(request, uploadData);

                string fileName = $"Ftz主號查詢結果_{DateTime.Now:yyyyMMddHHmmss}.xlsx";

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
        /// 併袋號查詢匯出 Excel
        /// </summary>
        [HttpPost]
        public async Task<JsonResult> ExportBagExcel(FtzBagQueryRequest request)
        {
            try
            {
                var workbook = await _ftzService.ExportBagExcel(request);

                string fileName = $"Ftz併袋號查詢結果_{DateTime.Now:yyyyMMddHHmmss}.xlsx";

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
