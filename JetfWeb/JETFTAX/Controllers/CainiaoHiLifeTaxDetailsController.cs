using NLog;
using Service.Files;
using JETFTAX.Models.CainiaoHiLifeTaxDetails;
using Service.EnumTax;
using Service.Services.CainiaoHiLifeTaxDetails;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class CainiaoHiLifeTaxDetailsController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileDownloadService _downloads;
        private readonly CainiaoHiLifeTaxDetailsService _cainiaoHiLifeTaxDetailsService;
        public CainiaoHiLifeTaxDetailsController(CainiaoHiLifeTaxDetailsService cainiaoHiLifeTaxDetailsService, FileDownloadService downloads)
        {
            _downloads = downloads;
            _cainiaoHiLifeTaxDetailsService = cainiaoHiLifeTaxDetailsService;
        }

        

        [UserAuthorize(Authority.CainiaoHiLifeTax)]
        public ActionResult Index()
        {
            CainiaoHiLifeTaxDetailsViewModel vm = new CainiaoHiLifeTaxDetailsViewModel();
            List<SelectListItem> dateTimeList = new List<SelectListItem>();
            vm.StartDate = $"{DateTime.Now.ToString("yyyy-MM-dd")} 00:00:00";
            vm.EndDate = $"{DateTime.Now.ToString("yyyy-MM-dd")} 23:59:59";

            return View(vm);
        }

        [HttpPost]
        [UserAuthorize(Authority.CainiaoHiLifeTax)]
        public ActionResult GetExcel(CainiaoHiLifeTaxDetailsViewModel vm)
        {
            var handle = string.Empty;
            var fileName = $"萊爾富接收稅金明細表{DateTime.Now.ToString("yyyyMMddHHmmss")}.xlsx";
            var msg = "";
            try
            {
                var workbook = _cainiaoHiLifeTaxDetailsService.GetWorkbook(vm.StartDate, vm.EndDate);

                handle = _downloads.Save(workbook);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "CainiaoHiLifeTaxDetailsController.GetExcel 發生錯誤");
                msg = ex.Message;
            }

            return Json(new { fileGuid = handle, fileName = fileName, msg = msg });
        }
    }
}