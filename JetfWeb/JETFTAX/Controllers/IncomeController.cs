using NLog;
using Service.Files;
using JETFTAX.Models;
using NPOI.SS.UserModel;
using Service.EnumTax;
using Service.Models;
using Service.Services;
using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class IncomeController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileDownloadService _downloads;
        private readonly IncomeService _incomeService;

        public IncomeController(IncomeService incomeService, FileDownloadService downloads)
        {
            _downloads = downloads;
            _incomeService = incomeService;
        }


        /// <summary>
        /// 營收報表
        /// </summary>
        /// <returns></returns>
        //[UserAuthorize("1")]
        [UserAuthorize(Authority.IncomeReport)]
        public ActionResult IncomeReport()
        {
            IncomeReportViewModel vm = new IncomeReportViewModel()
            {
                sDate = DateTime.Now.ToString("yyyy-MM-dd"),
                eDate = DateTime.Now.ToString("yyyy-MM-dd")
            };
            return View(vm);
        }

        /// <summary>
        /// 營收報表-Excel
        /// </summary>
        /// <param name="vm"></param>
        /// <returns></returns>
        //[UserAuthorize("1")]
        [UserAuthorize(Authority.IncomeReport)]
        public ActionResult IncomeReportExcel(IncomeReportViewModel vm)
        {
            string sDate = Convert.ToDateTime(vm.sDate).ToString("yyyyMMdd");
            string eDate = Convert.ToDateTime(vm.eDate).ToString("yyyyMMdd");

            string msg = "";
            var handle = string.Empty;
            string fileName = "";

            fileName = $"{sDate}~{eDate}-營收報表.xlsx";

            try
            {
                if (vm.rdoSearchType == "Yes")
                {
                    //重新轉檔
                    _incomeService.Insert_Income_Report(vm.sDate, vm.eDate);
                }

                IWorkbook workbook = _incomeService.GetIncomeReportWorkbook(sDate, eDate);
                handle = _downloads.Save(workbook);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "營收報表-Excel時發生錯誤");
                msg = ex.Message;
            }
           
            return Json(new { fileGuid = handle, fileName = fileName, msg = msg });
        }

        /// <summary>
        /// 營收報表-到港日
        /// </summary>
        /// <returns></returns>
        //[UserAuthorize("1")]
        [UserAuthorize(Authority.IncomeEtaReport)]
        public ActionResult IncomeETAReport()
        {
            IncomeReportViewModel vm = new IncomeReportViewModel()
            {
                sDate = DateTime.Now.ToString("yyyy-MM-dd"),
                eDate = DateTime.Now.ToString("yyyy-MM-dd")
            };
            return View(vm);
        }

        /// <summary>
        /// 營收報表-到港日-Excel
        /// </summary>
        /// <param name="vm"></param>
        /// <returns></returns>
        //[UserAuthorize("1")]
        [UserAuthorize(Authority.IncomeEtaReport)]
        public ActionResult IncomeETAReportExcel(IncomeReportViewModel vm)
        {
            if (vm.rdoSearchType == "Yes")
            {
                //重新轉檔
                _incomeService.Insert_Income_ETA_Report(vm.sDate, vm.eDate);
            }

            string sDate = Convert.ToDateTime(vm.sDate).ToString("yyyyMMdd");
            string eDate = Convert.ToDateTime(vm.eDate).ToString("yyyyMMdd");

            IWorkbook workbook = _incomeService.GetIncomeETAReportWorkbook(sDate, eDate);

            string fileName = "";

            fileName = $"{sDate}~{eDate}-營收報表-到港日.xlsx";

            var handle = _downloads.Save(workbook);

            return Json(new { fileGuid = handle, fileName = fileName, msg = "" });
        }

        /// <summary>
        /// 營收總表及明細表
        /// </summary>
        /// <returns></returns>
        //[UserAuthorize("1")]
        [UserAuthorize(Authority.IncomeDetails)]
        public ActionResult IncomeDetailsReport()
        {
            List<SelectListItem> sourceList = new List<SelectListItem>();
            sourceList.Add(new SelectListItem() { Text = "海運", Value = "SEA" });
            sourceList.Add(new SelectListItem() { Text = "空運", Value = "ETL" });

            IncomeReportViewModel vm = new IncomeReportViewModel()
            {
                sDate = DateTime.Now.ToString("yyyy-MM-dd"),
                eDate = DateTime.Now.ToString("yyyy-MM-dd"),
                ddlSourceList = sourceList
            };


            return View(vm);
        }

        /// <summary>
        /// 營收總表及明細表-Excel
        /// </summary>
        /// <param name="vm"></param>
        /// <returns></returns>
        //[UserAuthorize("1")]
        [UserAuthorize(Authority.IncomeDetails)]
        public ActionResult IncomeDetailsReportExcel(IncomeReportViewModel vm)
        {
            string fileName = "";
            string sDate = Convert.ToDateTime(vm.sDate).ToString("yyyyMMdd");
            string eDate = Convert.ToDateTime(vm.eDate).ToString("yyyyMMdd");
            IWorkbook workbook;
            if (vm.source == "SEA")
            {
                workbook = _incomeService.GetIncomeDetailsSeaReportWorkbook(vm.source, sDate, eDate);
                fileName = $"{sDate}~{eDate}-海運-營收總表及明細表.xlsx";
            }
            else {
                workbook = _incomeService.GetIncomeDetailsEtlReportWorkbook(vm.source, sDate, eDate);
                fileName = $"{sDate}~{eDate}-空運-營收總表及明細表.xlsx";
            }

            var handle = _downloads.Save(workbook);

            return Json(new { fileGuid = handle, fileName = fileName, msg = "" });
        }
    }
}