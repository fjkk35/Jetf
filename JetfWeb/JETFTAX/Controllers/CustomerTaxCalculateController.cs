using NLog;
using Service.Files;
using Service.EnumTax;
using Service.Models;
using Service.Services.CustomerTaxCalculate;
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class CustomerTaxCalculateController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileDownloadService _downloads;
        private readonly CustomerTaxCalculateService _customerTaxCalculateService;

        public CustomerTaxCalculateController(CustomerTaxCalculateService customerTaxCalculateService, FileDownloadService downloads)
        {
            _downloads = downloads;
            _customerTaxCalculateService = customerTaxCalculateService;
        }

        // GET: CustomerTaxCalculate
        [UserAuthorize(Authority.CustomerTaxCalculate)]
        public ActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// 取得稅金時間列表
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public JsonResult GetTaxTimes()
        {
            try
            {
                var result = _customerTaxCalculateService.GetTaxTimes();
                return Json(result);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "取得稅金時間列表時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 匯出Excel
        /// </summary>
        /// <param name="taxTimeId">稅金時間ID</param>
        /// <param name="selectedDate">選擇日期</param>
        /// <returns></returns>
        [HttpPost]
        [UserAuthorize(Authority.CustomerTaxCalculate)]
        public ActionResult ExportExcel(int taxTimeId, string selectedDate)
        {
            try
            {
                if (taxTimeId <= 0)
                {
                    return Json(new
                    {
                        success = false,
                        message = "請選擇稅金時間"
                    });
                }

                if (string.IsNullOrEmpty(selectedDate))
                {
                    return Json(new
                    {
                        success = false,
                        message = "請選擇日期"
                    });
                }

                if (!DateTime.TryParse(selectedDate, out DateTime date))
                {
                    return Json(new
                    {
                        success = false,
                        message = "日期格式錯誤"
                    });
                }

                var result = _customerTaxCalculateService.ExportExcel(taxTimeId, date);

                if (result.Success)
                {
                    var handle = _downloads.Save(result.FileData);

                    return Json(new
                    {
                        success = true,
                        fileGuid = handle,
                        fileName = result.FileName,
                        recordCount = result.RecordCount
                    });
                }
                else
                {
                    return Json(new
                    {
                        success = false,
                        message = result.Message
                    });
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "匯出Excel時發生錯誤");
                return Json(new
                {
                    success = false,
                    message = $"匯出失敗：{ex.Message}"
                });
            }
        }
    }
}