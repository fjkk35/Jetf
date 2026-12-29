using NLog;
using Service.Files;
using Service.EnumTax;
using Service.Services.SeaWorkErrorOrderReport;
using Service.Services.SeaWorkRecognizance;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class SeaWorkRecognizanceController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileDownloadService _downloads;
        private readonly SeaWorkRecognizanceService _seaWorkRecognizanceService;

        public SeaWorkRecognizanceController(SeaWorkRecognizanceService seaWorkRecognizanceService, FileDownloadService downloads)
        {
            _downloads = downloads;
            _seaWorkRecognizanceService = seaWorkRecognizanceService;
        }

        // GET: SeaWorkRecognizance
        [UserAuthorize(Authority.SeaWorkRecognizance)]
        public ActionResult Index()
        {
            return View();
        }

        [UserAuthorize(Authority.SeaWorkRecognizance)]
        public ActionResult Download(string mainNumber)
        {
            var handle = string.Empty;
            var fileName = $"海快作業具結.xlsx";
            string msg = "";

            try
            {
                var mainNumberList = mainNumber
                    .Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries)
                    .Where(r => !string.IsNullOrWhiteSpace(r))
                    .Select(r => r.Trim())
                    .Distinct()
                    .ToList();

                var workbook = _seaWorkRecognizanceService.GetExcel(mainNumberList);
                handle = _downloads.Save(workbook);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "SeaWorkRecognizanceController.Download 發生錯誤");
                msg = ex.Message;
            }

            return Json(new { fileGuid = handle, fileName = fileName, msg = msg });

        }
    }
}