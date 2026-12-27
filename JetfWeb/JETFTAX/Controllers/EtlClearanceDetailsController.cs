using NLog;
using Service.Files;
using JETFTAX.Extensions;
using JETFTAX.Models.EtlClearanceDetails;
using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using Service.EnumTax;
using Service.Models;
using Service.Services;
using Service.Services.EtlClearanceDetails;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class EtlClearanceDetailsController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileDownloadService _downloads;
        private readonly ICurrentUser _currentUser;
        private readonly EtlClearanceDetailsService _etlClearanceDetailsService;

        public EtlClearanceDetailsController(
            EtlClearanceDetailsService etlClearanceDetailsService,
            ICurrentUser currentUser,
            FileDownloadService downloads)
        {
            _downloads = downloads;
            _currentUser = currentUser;
            _etlClearanceDetailsService = etlClearanceDetailsService;
        }

        /// <summary>
        /// 空快清關明細表
        /// </summary>
        /// <returns></returns>
        [UserAuthorize(Authority.EtlClearanceDetails)]
        public ActionResult Index()
        {
            EtlClearanceDetailsViewModel vm = new EtlClearanceDetailsViewModel();
            vm.sDate = DateTime.Now.ToString("yyyy-MM-dd") + " 00:00";
            vm.eDate = DateTime.Now.ToString("yyyy-MM-dd") + " 23:59";
            vm.dataTime = "CrtDateTime";
            return View(vm);
        }

        /// <summary>
        /// 空快清關明細表-Excel
        /// </summary>
        /// <param name="vm"></param>
        /// <returns></returns>
        //[UserAuthorize("1", "4", "6")]
        [UserAuthorize(Authority.EtlClearanceDetails)]
        public ActionResult EtlClearanceDetailsExcel(EtlClearanceDetailsViewModel vm)
        {
            string sDate = vm.sDate;
            string eDate = vm.eDate;
            string dataTime = vm.dataTime;
            string fileName = $"{sDate}～{eDate}-空快清關明細表.zip";
            var handle = string.Empty;
            string msg = "";
            IWorkbook workbook;
            try
            {
                var bytes = _etlClearanceDetailsService.GetExcels(sDate, eDate, dataTime);
                handle = _downloads.Save(bytes);

                //紀錄LOG
                _etlClearanceDetailsService.InsertLog_ClearanceWork(new LogClearanceWork()
                {
                    WorkName = "空快清關明細表",
                    DownloadTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    Ip = Request.GetClientIpAddress(),
                    UserId = _currentUser.UserId
                });
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "空快清關明細表-Excel時發生錯誤");
                msg = ex.Message;
            }
            return Json(new { fileGuid = handle, fileName = fileName, msg = msg });
        }
    }
}