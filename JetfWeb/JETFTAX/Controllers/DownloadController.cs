using Service.Files;
using JETFTAX.Extensions;
using JETFTAX.Models;
using NPOI.SS.UserModel;
using Service.EnumTax;
using Service.Models;
using Service.Services;
using System;
using System.Data;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class DownloadController : BaseController
    {
        private readonly FileDownloadService _downloads;
        private readonly FileStorageService _storage;
        private readonly DownloadService _downloadService;

        public DownloadController(
            DownloadService downloadService,
            FileDownloadService downloads,
            FileStorageService storage)
        {
            _downloads = downloads;
            _storage = storage;
            _downloadService = downloadService;
        }

        //[UserAuthorize("1", "2")]
        [UserAuthorize(Authority.DownloadModifySeaTaxG)]
        public ActionResult DownloadSeaModifyG()
        {
            DownloadSeaModifyGViewModel vm = new DownloadSeaModifyGViewModel();
            vm.sDate = DateTime.Now.ToString("yyyy-MM-dd");
            vm.eDate = DateTime.Now.ToString("yyyy-MM-dd");
            return View(vm);
        }

        /// <summary>
        /// 3-5.G類稅金調整明細表-Excel
        /// </summary>
        /// <param name="vm"></param>
        /// <returns></returns>
        //[UserAuthorize("1", "2")]
        [UserAuthorize(Authority.DownloadModifySeaTaxG)]
        public ActionResult SeaModifyGExcel(DownloadSeaModifyGViewModel vm)
        {
            string sDate = Convert.ToDateTime(vm.sDate).ToString("yyyyMMdd");
            string eDate = Convert.ToDateTime(vm.eDate).ToString("yyyyMMdd");
            DataTableModel dataTableModel = _downloadService.SeaModifyGReport(sDate, eDate);
            DataTable dt = dataTableModel.dt;

            IWorkbook workbook = _downloadService.GetSeaModifyGWorkbook(dt);

            string fileName = "";

            fileName = $"{sDate}~{eDate}-G類稅金調整明細表-{dt.Rows.Count}票.xlsx";

            var handle = _downloads.Save(workbook);

            return Json(new { fileGuid = handle, fileName = fileName, msg = dataTableModel.msg });
        }

        /// <summary>
        /// 3-6.海快TPCT及TIPC稅金調整明細表
        /// </summary>
        /// <returns></returns>
        //[UserAuthorize("1", "2")]
        [UserAuthorize(Authority.DownloadModifySeaTax)]
        public ActionResult DownloadSeaModify()
        {
            DownloadSeaModifyViewModel vm = new DownloadSeaModifyViewModel();
            vm.sDate = DateTime.Now.ToString("yyyy-MM-dd");
            vm.eDate = DateTime.Now.ToString("yyyy-MM-dd");
            return View(vm);
        }

        /// <summary>
        /// 3-6.海快TPCT及TIPC稅金調整明細表-Excel
        /// </summary>
        /// <param name="vm"></param>
        /// <returns></returns>
        //[UserAuthorize("1", "2")]
        [UserAuthorize(Authority.DownloadModifySeaTax)]
        public ActionResult SeaModifyExcel(DownloadSeaModifyViewModel vm)
        {
            string sDate = Convert.ToDateTime(vm.sDate).ToString("yyyyMMdd");
            string eDate = Convert.ToDateTime(vm.eDate).ToString("yyyyMMdd");
            DataTableModel dataTableModel = _downloadService.SeaModifyReport(sDate, eDate);
            DataTable dt = dataTableModel.dt;

            IWorkbook workbook = _downloadService.GetSeaModifyWorkbook(dt);

            string fileName = "";

            fileName = $"{sDate}~{eDate}-海快TPCT及TIPC稅金調整明細表-{dt.Rows.Count}票.xlsx";

            var handle = _downloads.Save(workbook);

            return Json(new { fileGuid = handle, fileName = fileName, msg = dataTableModel.msg });
        }

        /// <summary>
        /// 下載Excel檔案
        /// </summary>
        /// <param name="fileGuid"></param>
        /// <param name="fileName"></param>
        /// <returns></returns>
        [LoginFilter]
        [HttpGet]
        public virtual ActionResult DownloadFile(string fileGuid, string fileName)
        {
            var stream = _downloads.OpenOnce(fileGuid);
            if (stream == null) return new EmptyResult();
            return stream.DownloadAttachment(fileName);
        }

        /// <summary>
        /// 下載範例檔案
        /// </summary>
        /// <param name="filePath"></param>
        /// <param name="fileName"></param>
        /// <returns></returns>
        [LoginFilter]
        [HttpGet]
        public ActionResult DownloadExample(string filePath, string fileName)
        {
            return _storage.OpenExample(filePath).DownloadAttachment(fileName);
        }
    }
}
