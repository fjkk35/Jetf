using NLog;
using Service.Files;
using JETFTAX.Models.CainiaoYtoSeaTax;
using Service.EnumTax;
using Service.Services.CainiaoYtoSeaTax;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class CainiaoYtoSeaTaxController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileDownloadService _downloads;
        private readonly CainiaoYtoSeaTaxService _cainiaoYtoSeaTaxService;

        public CainiaoYtoSeaTaxController(CainiaoYtoSeaTaxService cainiaoYtoSeaTaxService, FileDownloadService downloads)
        {
            _downloads = downloads;
            _cainiaoYtoSeaTaxService = cainiaoYtoSeaTaxService;
        }

        [UserAuthorize(Authority.CainiaoYtoSeaTax)]
        public ActionResult Index()
        {
            CainiaoYtoSeaTaxViewModel vm = new CainiaoYtoSeaTaxViewModel();
            vm.DataDate = DateTime.Now.ToString("yyyy-MM-dd");
            return View(vm);
        }

        [HttpPost]
        [UserAuthorize(Authority.CainiaoYtoSeaTax)]
        public ActionResult Download(CainiaoYtoSeaTaxViewModel vm)
        {
            var handle = string.Empty;
            var fileName = string.Empty;
            var msg = "";
            try
            {
                string dataDate = Convert.ToDateTime(vm.DataDate).ToString("yyyyMMdd");
                var workbook = _cainiaoYtoSeaTaxService.GetCainiaoYtoSeaTax(dataDate, out var count);
                fileName = $"{dataDate}-淘寶圓通-{count}票.xlsx";
                handle = _downloads.Save(workbook);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "CainiaoYtoSeaTaxController.Download 發生錯誤");
                msg = ex.Message;
            }

            return Json(new { fileGuid = handle, fileName = fileName, msg = msg });
        }
    }
}
