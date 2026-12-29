using NLog;
using Service.Files;
using JETFTAX.Models.CainiaoTaixinStarTax;
using Service.EnumTax;
using Service.Services.CainiaoTaixinStarTax;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class CainiaoTaixinStarTaxController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileDownloadService _downloads;
        private readonly CainiaoTaixinStarTaxService _cainiaoTaixinStarTaxService;

        public CainiaoTaixinStarTaxController(CainiaoTaixinStarTaxService cainiaoTaixinStarTaxService, FileDownloadService downloads)
        {
            _downloads = downloads;
            _cainiaoTaixinStarTaxService = cainiaoTaixinStarTaxService;
        }

        public ActionResult Index()
        {
            CainiaoTaixinStarTaxViewModel vm = new CainiaoTaixinStarTaxViewModel();
            List<SelectListItem> dateTimeList = new List<SelectListItem>();
            dateTimeList.Add(new SelectListItem() { Text = "前一天22:00-當日08:00", Value = "1" });
            dateTimeList.Add(new SelectListItem() { Text = "當日08:00-當日16:00", Value = "2" });
            dateTimeList.Add(new SelectListItem() { Text = "當日21:00-當日22:00", Value = "3" });
            vm.DateTimeList = dateTimeList;

            vm.StartDate = $"{DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd")} 22:00:00";
            vm.EndDate = $"{DateTime.Now.ToString("yyyy-MM-dd")} 08:00:00";

            return View(vm);
        }

        [HttpPost]
        [UserAuthorize(Authority.CainiaoTaixinStarTax)]
        public ActionResult Download(CainiaoTaixinStarTaxViewModel vm)
        {
            var handle = string.Empty;
            var fileName = $"菜鳥超峰稅金{DateTime.Now.ToString("yyyyMMddHHmmss")}.xlsx";
            var msg = "";
            try
            {
                var workbook = _cainiaoTaixinStarTaxService.GetWorkbook(vm.StartDate, vm.EndDate);

                handle = _downloads.Save(workbook);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "CainiaoTaixinStarTaxController.Download 發生錯誤");
                msg = ex.Message;
            }

            return Json(new { fileGuid = handle, fileName = fileName, msg = msg });
        }
    }
}