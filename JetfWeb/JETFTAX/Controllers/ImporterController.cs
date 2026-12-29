using NLog;
using Service.Files;
using Service.EnumTax;
using Service.Models;
using Service.Services.BusinessRegistryNew;
using Service.Services.Importer;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class ImporterController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileDownloadService _downloads;
        private readonly ImporterService _importerService;

        public ImporterController(ImporterService importerService, FileDownloadService downloads)
        {
            _downloads = downloads;
            _importerService = importerService;
        }

        [UserAuthorize(Authority.Importer)]
        public ActionResult Index()
        {
            return View();
        }

        [UserAuthorize(Authority.Importer)]
        public async Task<ActionResult> Search(ImporterSearchType type, string phoneOrId)
        {
            try
            {
                var list = phoneOrId
                    .Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries)
                    .Where(r => !string.IsNullOrWhiteSpace(r))
                    .Select(r => r.Trim())
                    .ToList();

                if (list.Count > 100)
                    return Json(new ResponseModel()
                    {
                        msg = "一次最多只能查詢100筆"
                    });

                var result = await _importerService.Search(type, list);

                return Json(result);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "ImporterController.Search 發生錯誤");
                return Json(new ResponseModel()
                {
                    msg = ex.Message
                });
            }
        }

        [UserAuthorize(Authority.Importer)]
        public async Task<ActionResult> ExportExcel(ImporterSearchType type, string phoneOrId)
        {
            try
            {
                var list = phoneOrId
                    .Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries)
                    .Where(r => !string.IsNullOrWhiteSpace(r))
                    .Select(r => r.Trim())
                    .ToList();

                if (list.Count > 100)
                    return Json(new
                    {
                        success = false,
                        message = "一次最多只能匯出100筆資料"
                    });

                // 呼叫 Service 層的匯出方法
                var result = await _importerService.ExportExcel(type, list);

                if (result.success)
                {
                    var handle = _downloads.Save(result.fileData);

                    return Json(new
                    {
                        success = true,
                        fileGuid = handle,
                        fileName = result.fileName,
                        recordCount = result.recordCount
                    });
                }
                else
                {
                    return Json(new
                    {
                        success = false,
                        message = result.message
                    });
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "ImporterController.ExportExcel 發生錯誤");
                return Json(new
                {
                    success = false,
                    message = $"匯出失敗：{ex.Message}"
                });
            }
        }
    }
}