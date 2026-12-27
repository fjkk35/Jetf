using NLog;
using Service.Files;
using JETFTAX.Models.SeaWorkErrorOrderReport;
using NPOI.SS.Formula.Functions;
using NPOI.SS.UserModel;
using Service.EnumTax;
using Service.Services.SeaWorkErrorOrderReport;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class SeaWorkErrorOrderReportController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileDownloadService _downloads;
        private readonly SeaWorkErrorOrderReportService _seaWorkErrorOrderReportService;

        public SeaWorkErrorOrderReportController(SeaWorkErrorOrderReportService seaWorkErrorOrderReportService, FileDownloadService downloads)
        {
            _downloads = downloads;
            _seaWorkErrorOrderReportService = seaWorkErrorOrderReportService;
        }

        // GET: SeaWorkErrorOrderReport
        [UserAuthorize(Authority.SeaWorkErrorOrderReport)]
        public ActionResult Index()
        {
            return View();
        }

        [UserAuthorize(Authority.SeaWorkErrorOrderReport)]
        public ActionResult Download(string mainNumber)
        {
            var handle = string.Empty;
            var fileName = $"海快錯單作業.xlsx";
            string msg = "";

            try
            {
                var mainNumberList = mainNumber
                    .Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries)
                    .Where(r => !string.IsNullOrWhiteSpace(r))
                    .Select(r => r.Trim())
                    .Distinct()
                    .ToList();

                var workbook = _seaWorkErrorOrderReportService.GetSeaWorkErrorOrderWorkbook(mainNumberList);
                handle = _downloads.Save(workbook);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "SeaWorkErrorOrderReportController.Download 發生錯誤");
                msg = ex.Message;
            }

            return Json(new { fileGuid = handle, fileName = fileName, msg = msg });

        }
    }
}