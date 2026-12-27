using NLog;
using Service.Files;
using JETFTAX.Models.EtlErrorG;
using NPOI.SS.UserModel;
using Service.EnumTax;
using Service.Services.EtlErrorG;
using System;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class EtlErrorGController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileDownloadService _downloads;

        private readonly EtlErrorGService _etlErrorGService;

        public EtlErrorGController(EtlErrorGService etlErrorGService, FileDownloadService downloads)
        {
            _downloads = downloads;
            _etlErrorGService = etlErrorGService;
        }

        // GET: EtlErrorG
        public ActionResult Index()
        {
            EtlErrorGViewModel vm = new EtlErrorGViewModel()
            {
                SDate = $"{DateTime.Now.ToString("yyyy-MM-dd")} 00:00:00",
                EDate = $"{DateTime.Now.ToString("yyyy-MM-dd")} 23:59:59",
            };
            return View(vm);
        }

        /// <summary>
        /// 空快B6F錯單G報表-Excel
        /// </summary>
        /// <param name="vm"></param>
        /// <returns></returns>
        //[UserAuthorize("1", "2", "3", "4", "6")]
        [UserAuthorize(Authority.EtlErrorG)]
        public async Task<ActionResult> EtlErrorGExcel(EtlErrorGViewModel vm)
        {
            string sDate = vm.SDate;
            string eDate = vm.EDate;
            string fileName = $"{sDate}~{eDate}-空快B6F錯單G報表.xlsx";
            var handle = string.Empty;
            string msg = "";
            IWorkbook workbook;
            try
            {
                workbook = await _etlErrorGService.GetEtlErrorGWorkbookAsync(sDate, eDate,vm.IsSearch);
                handle = _downloads.Save(workbook);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "空快B6F錯單G報表-Excel時發生錯誤");
                msg = ex.Message;
            }
            return Json(new { fileGuid = handle, fileName = fileName, msg = msg });
        }

    }
}