using NLog;
using Service.Files;
using JETFTAX.Extensions;
using JETFTAX.Models;
using Service.EnumTax;
using Service.Models;
using Service.Services;
using Service.Services.SeaCustomerShippingDetails;
using System;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class SeaCustomerShippingDetailsController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileDownloadService _downloads;
        private readonly DropDownListService _dropDownListService;
        private readonly SeaCustomerShippingDetailsService _seaCustomerShippingDetailsService;

        public SeaCustomerShippingDetailsController(
            DropDownListService dropDownListService,
            SeaCustomerShippingDetailsService seaCustomerShippingDetailsService,
            FileDownloadService downloads)
        {
            _downloads = downloads;
            _dropDownListService = dropDownListService;
            _seaCustomerShippingDetailsService = seaCustomerShippingDetailsService;
        }

        [UserAuthorize(Authority.SeaCustomerShippingDetails)]
        public ActionResult Index()
        {
            return View();
        }

        [HttpGet]
        [UserAuthorize(Authority.SeaCustomerShippingDetails)]
        public JsonResult GetWarehouseList()
        {
            return Json(_dropDownListService.GetSeaTaxTypeList().ToSelectListItems());
        }

        [HttpGet]
        [UserAuthorize(Authority.SeaCustomerShippingDetails)]
        public JsonResult GetCustomerList()
        {
            return Json(_dropDownListService.GetSeaCustomerList().ToSelectListItems());
        }

        [HttpPost]
        [UserAuthorize(Authority.SeaCustomerShippingDetails)]
        public JsonResult DownloadExcel(SeaCustomerShippingDetailsRequest request)
        {
            try
            {
                var exportResult = _seaCustomerShippingDetailsService.Export(
                    request?.DataType,
                    request?.DespatchName,
                    request?.SDate,
                    request?.EDate);

                if (exportResult.status != Status.success ||
                    exportResult.FileBytes == null ||
                    exportResult.FileBytes.Length == 0)
                {
                    return Json(new
                    {
                        fileGuid = string.Empty,
                        fileName = string.Empty,
                        msg = exportResult.msg
                    });
                }

                var files = exportResult.Files
                    .Where(x => x.FileBytes != null && x.FileBytes.Length > 0)
                    .Select(x =>
                    {
                        var handle = _downloads.Save(x.FileBytes);

                        return new
                        {
                            fileGuid = handle,
                            fileName = x.FileName
                        };
                    })
                    .ToList();

                if (!files.Any())
                {
                    return Json(new
                    {
                        fileGuid = string.Empty,
                        fileName = string.Empty,
                        msg = exportResult.msg
                    });
                }

                return Json(new
                {
                    fileGuid = files[0].fileGuid,
                    fileName = files[0].fileName,
                    files = files,
                    msg = exportResult.msg
                });
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "SeaCustomerShippingDetailsController.DownloadExcel 發生錯誤");
                return Json(new
                {
                    fileGuid = string.Empty,
                    fileName = string.Empty,
                    msg = ex.Message
                });
            }
        }
    }
}
