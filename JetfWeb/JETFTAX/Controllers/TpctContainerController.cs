using NLog;
using Service.Files;
using NPOI.SS.UserModel;
using Service.EnumTax;
using Service.Services;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class TpctContainerController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileDownloadService _downloads;
        private readonly TpctContainerService _tpctContainerService;

        public TpctContainerController(TpctContainerService tpctContainerService, FileDownloadService downloads)
        {
            _downloads = downloads;
            _tpctContainerService = tpctContainerService;
        }

        // GET: TpctContainer
        public ActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public JsonResult Download(string data)
        {
            var handle = string.Empty;
            string fileName = $"{DateTime.Now.Date.ToString("yyyyMMdd")}TPCT貨櫃動態查詢.xlsx";
            string msg = "";
            try
            {
                List<string> list = data.Split('\n')
                                       .Select(line => (line.Length > 11 ? line.Substring(0, 11) : line))
                                       .Where(line => !string.IsNullOrWhiteSpace(line))
                                       .ToList();

                IWorkbook workbook = _tpctContainerService.Download(list);

                handle = _downloads.Save(workbook);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "TpctContainerController.Download 發生錯誤");
                msg = ex.Message;
            }

            return Json(new { fileGuid = handle, fileName = fileName, msg = msg });
        }
    }
}