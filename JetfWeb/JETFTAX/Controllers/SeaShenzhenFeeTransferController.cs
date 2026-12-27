using NLog;
using Service.Files;
using Service.EnumTax;
using Service.Models;
using Service.Services.SeaShenzhenOriginal;
using Service.Services.SeaShenzhenOriginal.Domain;
using System;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    /// <summary>
    /// 新遞深圳稅金轉檔。
    /// </summary>
    public class SeaShenzhenFeeTransferController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileDownloadService _downloads;
        private readonly SeaShenzhenFeeTransferService _seaShenzhenFeeTransferService;

        public SeaShenzhenFeeTransferController(SeaShenzhenFeeTransferService seaShenzhenFeeTransferService, FileDownloadService downloads)
        {
            _downloads = downloads;
            _seaShenzhenFeeTransferService = seaShenzhenFeeTransferService;
        }

        [UserAuthorize(Authority.SeaShenzhenFeeTransfer)]
        public ActionResult Index()
        {
            return View();
        }

        [HttpPost]
        [UserAuthorize(Authority.SeaShenzhenFeeTransfer)]
        public JsonResult Transfer(SeaShenzhenFeeTransferRequest request)
        {
            try
            {
                var result = _seaShenzhenFeeTransferService.Transfer(request);
                const string message = "轉檔完成";

                return Json(new ResponseModel
                {
                    status = Status.success,
                    msg = message,
                    ReturnObject = new
                    {
                        result.DataDate,
                        result.SourceCount,
                        result.DeletedCount,
                        result.CreatedCount,
                        result.ExceptionCount,
                        Exceptions = result.Exceptions,
                        message
                    }
                });
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "SeaShenzhenFeeTransferController.Transfer 發生錯誤");
                return Json(new ResponseModel
                {
                    status = Status.error,
                    msg = ex.Message
                });
            }
        }

        [HttpPost]
        [UserAuthorize(Authority.SeaShenzhenFeeTransfer)]
        public JsonResult ExportExceptions(SeaShenzhenFeeTransferExceptionExportRequest request)
        {
            try
            {
                var fileBytes = _seaShenzhenFeeTransferService.ExportExceptionExcel(request);
                var fileName = BuildExceptionFileName(request?.DataDate);

                var fileGuid = _downloads.Save(fileBytes);

                return Json(new
                {
                    fileGuid,
                    fileName,
                    msg = string.Empty
                });
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "SeaShenzhenFeeTransferController.ExportExceptions 發生錯誤");
                return Json(new
                {
                    fileGuid = string.Empty,
                    fileName = string.Empty,
                    msg = ex.Message
                });
            }
        }

        private static string BuildExceptionFileName(string dataDate)
        {
            var label = string.IsNullOrWhiteSpace(dataDate)
                ? DateTime.Now.ToString("yyyyMMdd")
                : dataDate.Trim();

            return $"新遞稅金轉檔異常明細_{label}.xlsx";
        }
    }
}
