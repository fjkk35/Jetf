using NLog;
using Service.Files;
using Service.Models;
using Service.Services.ScanCargoCustomerDiff;
using System;
using Microsoft.AspNetCore.Mvc;

namespace JETFTAX.Controllers
{
    public class ScanCargoCustomerDiffController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileDownloadService _downloads;
        private readonly ScanCargoCustomerDiffService _service;

        public ScanCargoCustomerDiffController(ScanCargoCustomerDiffService service, FileDownloadService downloads)
        {
            _downloads = downloads;
            _service = service;
        }

        /// <summary>
        /// 刷槍作業差異表
        /// </summary>
        /// <returns></returns>
        public ActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// 取得作業地區下拉選項
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public JsonResult GetDataTypeList()
        {
            try
            {
                var list = _service.GetDataTypeList();
                return Json(list);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "取得作業地區下拉選項時發生錯誤");
                return Json(new { error = ex.Message });
            }
        }

        /// <summary>
        /// 匯出 Excel
        /// </summary>
        /// <param name="startTime">開始時間</param>
        /// <param name="endTime">結束時間</param>
        /// <param name="dataType">作業地區</param>
        /// <returns></returns>
        [HttpPost]
        public JsonResult ExportExcel(string startTime, string endTime, string dataType)
        {
            var handle = string.Empty;
            string fileName = $"{startTime}~{endTime}-刷槍作業差異表.xlsx";
            string msg = "";

            try
            {
                var workbook = _service.ExportExcel(startTime, endTime, dataType);

                handle = _downloads.Save(workbook);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "匯出 Excel時發生錯誤");
                msg = ex.Message;
            }

            return Json(new { fileGuid = handle, fileName = fileName, msg = msg });
        }
    }
}