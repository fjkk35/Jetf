using NLog;
using Service.Files;
using JETFTAX.Models.CainiaoSevenElevenSeaTax;
using Service.EnumTax;
using Service.Services.CainiaoSevenElevenSeaTax;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class CainiaoSevenElevenSeaTaxController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileDownloadService _downloads;
        private readonly CainiaoSevenElevenSeaTaxService _cainiaoSevenElevenSeaTaxService;

        public CainiaoSevenElevenSeaTaxController(
            CainiaoSevenElevenSeaTaxService cainiaoSevenElevenSeaTaxService,
            FileDownloadService downloads)
        {
            _downloads = downloads;
            _cainiaoSevenElevenSeaTaxService = cainiaoSevenElevenSeaTaxService;
        }

        [UserAuthorize(Authority.CainiaoSevenElevenSeaTax)]
        public ActionResult Index()
        {
            CainiaoSevenElevenSeaTaxViewModel vm = new CainiaoSevenElevenSeaTaxViewModel();
            vm.DataDate = DateTime.Now.ToString("yyyy-MM-dd");
            return View(vm);
        }

        [HttpPost]
        [UserAuthorize(Authority.CainiaoSevenElevenSeaTax)]
        public ActionResult Download(CainiaoSevenElevenSeaTaxViewModel vm)
        {
            var handle = string.Empty;
            var fileName = $"菜鳥7-11海運稅金{DateTime.Now.ToString("yyyyMMddHHmmss")}.xlsx";
            var msg = "";
            try
            {
                string dataDate = Convert.ToDateTime(vm.DataDate).ToString("yyyyMMdd");
                var workbook = _cainiaoSevenElevenSeaTaxService.GetCainiaoSevenElevenSeaTax(dataDate);
                handle = _downloads.Save(workbook);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "CainiaoSevenElevenSeaTaxController.Download 發生錯誤");
                msg = ex.Message;
            }

            return Json(new { fileGuid = handle, fileName = fileName, msg = msg });
        }
    }
}