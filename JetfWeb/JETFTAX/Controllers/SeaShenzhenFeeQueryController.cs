using NLog;
using Service.Files;
using Service.EnumTax;
using Service.Extensions;
using Service.Services.SeaShenzhenOriginal;
using Service.Services.SeaShenzhenOriginal.Domain;
using System;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    /// <summary>
    /// 新遞稅金資料查詢控制器。
    /// </summary>
    public class SeaShenzhenFeeQueryController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileDownloadService _downloads;
        private readonly SeaShenzhenFeeQueryService _seaShenzhenFeeQueryService;

        public SeaShenzhenFeeQueryController(SeaShenzhenFeeQueryService seaShenzhenFeeQueryService, FileDownloadService downloads)
        {
            _downloads = downloads;
            _seaShenzhenFeeQueryService = seaShenzhenFeeQueryService;
        }

        [UserAuthorize(Authority.SeaShenzhenFeeQuery)]
        public ActionResult Index()
        {
            return View();
        }

        [HttpPost]
        [UserAuthorize(Authority.SeaShenzhenFeeQuery)]
        public JsonResult SearchData(SeaShenzhenFeeQueryRequest request)
        {
            try
            {
                var result = _seaShenzhenFeeQueryService.GetData(request);
                return Json(new
                {
                    Data = result.Data,
                    TotalCount = result.TotalCount
                });
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "SeaShenzhenFeeQueryController.SearchData 發生錯誤");
                return Json(new
                {
                    error = ex.Message
                });
            }
        }

        [HttpPost]
        [UserAuthorize(Authority.SeaShenzhenFeeQuery)]
        public JsonResult ExportExcel(SeaShenzhenFeeQueryRequest request)
        {
            try
            {
                var fileBytes = _seaShenzhenFeeQueryService.ExportExcel(request);
                var fileName = BuildFileName(request);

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
                Logger.Error(ex, "SeaShenzhenFeeQueryController.ExportExcel 發生錯誤");
                return Json(new
                {
                    fileGuid = string.Empty,
                    fileName = string.Empty,
                    msg = ex.Message
                });
            }
        }

        [HttpGet]
        [UserAuthorize(Authority.SeaShenzhenFeeQuery)]
        public JsonResult GetTaxPaymentOptions()
        {
            var list = new[]
            {
                new { Value = string.Empty, Text = "全部" }
            }.Concat(Enum.GetValues(typeof(ShenzhenTaxPayment))
                .Cast<ShenzhenTaxPayment>()
                .Select(item => new
                {
                    Value = item.ToString(),
                    Text = item + "-" + item.ToDescription()
                }))
                .ToList();

            return Json(list);
        }

        [HttpGet]
        [UserAuthorize(Authority.SeaShenzhenFeeQuery)]
        public JsonResult GetDataTypeOptions()
        {
            var list = new[]
            {
                new { Value = string.Empty, Text = "全部" }
            }.Concat(Enum.GetValues(typeof(SeaShenzhenTaxDataType))
                .Cast<SeaShenzhenTaxDataType>()
                .Select(item => new
                {
                    Value = item.ToString(),
                    Text = item.ToDescription()
                }))
                .ToList();

            return Json(list);
        }

        private static string BuildFileName(SeaShenzhenFeeQueryRequest request)
        {
            var startDate = NormalizeDateLabel(request?.DataDateStart);
            var endDate = NormalizeDateLabel(request?.DataDateEnd);

            if (!string.IsNullOrWhiteSpace(startDate) || !string.IsNullOrWhiteSpace(endDate))
            {
                return $"新遞稅金資料查詢_{startDate}_{endDate}.xlsx";
            }

            return "新遞稅金資料查詢.xlsx";
        }

        private static string NormalizeDateLabel(string value)
        {
            DateTime dateValue;
            if (DateTime.TryParse(value, out dateValue))
            {
                return dateValue.ToString("yyyyMMdd");
            }

            var trimmedValue = (value ?? string.Empty).Trim().Replace("-", string.Empty).Replace("/", string.Empty);
            return trimmedValue;
        }
    }
}
