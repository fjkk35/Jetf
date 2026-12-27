using NLog;
using Service.Files;
using JETFTAX.Models.CCLWork;
using JETFTAX.Models.TransferBagReport;
using NPOI.SS.UserModel;
using Service.Services;
using Service.Services.ScanCargoCustomer;
using Service.Services.TransferBagReport;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using Microsoft.AspNetCore.Mvc;

namespace JETFTAX.Controllers
{
    public class TransferBagReportController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileDownloadService _downloads;
        private readonly TransferBagReportService _transferBagReportService;

        public TransferBagReportController(TransferBagReportService transferBagReportService, FileDownloadService downloads)
        {
            _downloads = downloads;
            _transferBagReportService = transferBagReportService;
        }

        // GET: TransferBagReport
        public ActionResult Index()
        {
            var vm = new TransferBagReportViewModel();
            DateTime date = DateTime.Now;
            vm.StartDate = $"{date.ToString("yyyy-MM-dd")} 00:00:00";
            vm.EndDate = $"{date.ToString("yyyy-MM-dd")} 23:59:59";
            return View(vm);
        }

        public ActionResult Excel(TransferBagReportViewModel vm)
        {
            string fileName = $"接駁袋數統計表.xlsx";
            var handle = string.Empty;
            string msg = "";

            try
            {
                var result = _transferBagReportService.GetWorkbook(vm.StartDate, vm.EndDate);

                var workbook = result;
                handle = _downloads.Save(workbook);

            }
            catch (Exception ex)
            {
                Logger.Error(ex, "TransferBagReportController.Excel 發生錯誤");
                msg = ex.Message;
            }
           

            return Json(new { fileGuid = handle, fileName = fileName, msg = msg });
        }
    }
}