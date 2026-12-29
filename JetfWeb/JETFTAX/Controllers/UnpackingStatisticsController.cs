using NLog;
using JETFTAX.Extensions;
using Service.EnumTax;
using Service.Models;
using Service.Services.UnpackingStatistics;
using System;
using System.IO;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class UnpackingStatisticsController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly UnpackingStatisticsService _service;

        public UnpackingStatisticsController(UnpackingStatisticsService service) 
        {
            _service = service;
        }

        [UserAuthorize(Authority.UnpackingStatistics)]
        public ActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// 取得拆袋統計彙總資料(JSON) 不使用 ViewModel
        /// </summary>
        [HttpGet]
        [UserAuthorize(Authority.UnpackingStatistics)]
        public ActionResult GetData(string startDate, string endDate)
        {
            try
            {
                var data = _service.GetPivotData(startDate, endDate);
                return Json(data);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "取得拆袋統計彙總資料時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 匯出 Excel
        /// </summary>
        [HttpPost]
        [UserAuthorize(Authority.UnpackingStatistics)]
        public ActionResult Export(string startDate, string endDate)
        {
            var fileName = $"拆袋統計表_{DateTime.Now:yyyyMMddHHmmss}.xlsx";
            try
            {
                // 檢查參數是否為空
                if (string.IsNullOrEmpty(startDate) || string.IsNullOrEmpty(endDate))
                {
                    Response.StatusCode = 400;
                    Response.ContentType = "application/json";
                    return Json(new { error = true, msg = "日期參數不能為空" });
                }

                var wb = _service.GetWorkbook(startDate, endDate);
                using (var ms = new MemoryStream())
                {
                    wb.Write(ms);
                    var data = ms.ToArray();
                    
                    // 檢查資料是否有效
                    if (data == null || data.Length == 0)
                    {
                        Response.StatusCode = 500;
                        Response.ContentType = "application/json";
                        return Json(new { error = true, msg = "產生檔案失敗" });
                    }
                    
                    // 直接返回檔案流給前端 Blob API 使用
                    return data.ExcelDownload(fileName);
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "匯出 Excel時發生錯誤");
                // 錯誤時返回 JSON，前端可以透過 Content-Type 判斷
                Response.StatusCode = 500;
                Response.ContentType = "application/json";
                return Json(new { error = true, msg = ex.Message });
            }
        }
    }
}