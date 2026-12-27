using NLog;
using Service.Files;
using JETFTAX.Extensions;
using Service.EnumTax;
using Service.Models;
using Service.Services.DeliveryAssistant;
using Service.Services.DeliveryAssistant.Domain;
using System;
using System.IO;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class DeliveryAssistantController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileStorageService _storage;
        private readonly DeliveryAssistantService _deliveryAssistantService;

        public DeliveryAssistantController(DeliveryAssistantService deliveryAssistantService, FileStorageService storage)
        {
            _storage = storage;
            _deliveryAssistantService = deliveryAssistantService;
        }

        // GET: DeliveryAssistant
        public ActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// 取得作業地區清單
        /// </summary>
        [HttpGet]
        public JsonResult GetDataTypeList()
        {
            try
            {
                var list = _deliveryAssistantService.GetDataTypeList();
                return Json(list);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "取得作業地區清單時發生錯誤");
                return Json(new { error = ex.Message });
            }
        }

        /// <summary>
        /// 取得派件公司清單
        /// </summary>
        [HttpGet]
        public JsonResult GetTransList()
        {
            try
            {
                var list = _deliveryAssistantService.GetTransList();
                return Json(list);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "取得派件公司清單時發生錯誤");
                return Json(new { error = ex.Message });
            }
        }

        /// <summary>
        /// 匯出 Excel
        /// </summary>
        [HttpPost]
        public ActionResult ExportExcel(DeliveryAssistantRequest request)
        {
            try
            {
                var fileBytes = _deliveryAssistantService.ExportExcel(request);

                string startDate = DateTime.TryParse(request.StartDate, out var sd) ? sd.ToString("yyyyMMdd") : "";
                string endDate = DateTime.TryParse(request.EndDate, out var ed) ? ed.ToString("yyyyMMdd") : "";
                string fileName = $"派送助理_{startDate}_{endDate}.xlsx";

                return fileBytes.ExcelDownload(fileName);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "匯出 Excel時發生錯誤");
                return Json(new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// 上傳 Excel 並呼叫外部 API
        /// </summary>
        [HttpPost]
        public JsonResult UploadOrderInfo(IFormFile file)
        {
            ResponseModel result = new ResponseModel();
            try
            {
                if (!file.HasContent())
                {
                    result.status = Status.error;
                    result.msg = "未選擇檔案";
                    return Json(result);
                }

                if (Path.GetExtension(file.FileName).ToLower() != ".xlsx")
                {
                    result.status = Status.error;
                    result.msg = "副檔名需為 xlsx";
                    return Json(result);
                }

                string filePath = _storage.SaveUpload(file);

                result = _deliveryAssistantService.UploadOrderInfo(filePath);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "上傳 Excel 並呼叫外部 API時發生錯誤");
                result.status = Status.error;
                result.msg = ex.Message;
            }

            return Json(result);
        }
    }
}