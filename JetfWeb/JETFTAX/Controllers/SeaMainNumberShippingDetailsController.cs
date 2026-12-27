using NLog;
using Service.Files;
using JETFTAX.Models;
using Service.EnumTax;
using Service.Models;
using Service.Services.SeaMainNumberShippingDetails;
using System;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class SeaMainNumberShippingDetailsController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileDownloadService _downloads;
        private readonly SeaMainNumberShippingDetailsService _seaMainNumberShippingDetailsService;

        public SeaMainNumberShippingDetailsController(
            SeaMainNumberShippingDetailsService seaMainNumberShippingDetailsService,
            FileDownloadService downloads)
        {
            _downloads = downloads;
            _seaMainNumberShippingDetailsService = seaMainNumberShippingDetailsService;
        }

        [UserAuthorize(Authority.SeaMainNumberShippingDetails)]
        public ActionResult Index()
        {
            return View();
        }

        [HttpPost]
        [UserAuthorize(Authority.SeaMainNumberShippingDetails)]
        public JsonResult DownloadExcel(SeaMainNumberShippingDetailsRequest request)
        {
            try
            {
                var exportResult = _seaMainNumberShippingDetailsService.Export(request?.MainNumbers);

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
                Logger.Error(ex, "SeaMainNumberShippingDetailsController.DownloadExcel 發生錯誤");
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
