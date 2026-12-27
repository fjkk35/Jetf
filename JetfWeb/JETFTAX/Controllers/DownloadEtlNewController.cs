using NLog;
using Service.Files;
using JETFTAX.Models;
using Service.EnumTax;
using Service.Models;
using Service.Models.DownloadEtlNew;
using Service.Services;
using Service.Services.DownloadEtlNew;
using System;
using System.Threading;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class DownloadEtlNewController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileDownloadService _downloads;
        private readonly ICurrentUser _currentUser;
        private readonly DownloadEtlNewService _downloadEtlNewService;
        private static readonly SemaphoreSlim UploadEtlSemaphore = new SemaphoreSlim(1, 1);
        private static string UploadEtlExecutingUserId = string.Empty;

        public DownloadEtlNewController(
            DownloadEtlNewService downloadEtlNewService,
            ICurrentUser currentUser,
            FileDownloadService downloads)
        {
            _downloads = downloads;
            _currentUser = currentUser;
            _downloadEtlNewService = downloadEtlNewService;
        }

        [UserAuthorize(Authority.DownloadEtlTax)]
        public ActionResult Index()
        {
            return View();
        }

        [UserAuthorize(Authority.DownloadEtlTax)]
        public JsonResult UploadEtl(DownloadEtlViewModel vm)
        {
            var responseModel = new ResponseModel();

            if (!UploadEtlSemaphore.Wait(0))
            {
                responseModel.status = Status.error;
                responseModel.msg = $"[{UploadEtlExecutingUserId}]正在執行轉檔，請等待執行完成後再試";
                return Json(responseModel);
            }

            try
            {
                var userId = _currentUser.UserId;
                UploadEtlExecutingUserId = userId;
                responseModel = _downloadEtlNewService.UploadEtl(vm.date, vm.timeBetween, vm.sTime, vm.eTime, userId);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "DownloadEtlNewController.UploadEtl 發生錯誤");
                responseModel.status = Status.error;
                responseModel.msg = ex.Message;
            }
            finally
            {
                UploadEtlExecutingUserId = string.Empty;
                UploadEtlSemaphore.Release();
            }

            return Json(responseModel);
        }

        [UserAuthorize(Authority.DownloadEtlTax)]
        public ActionResult EtlExcel(DownloadEtlViewModel vm)
        {
            var dataDate = Convert.ToDateTime(vm.date).ToString("yyyyMMdd");
            var handle = string.Empty;
            var fileName = _downloadEtlNewService.GetEtlFileName(dataDate, vm.timeBetween, vm.company);
            var msg = string.Empty;

            try
            {
                if (!string.IsNullOrEmpty(fileName))
                {
                    var reportResult = _downloadEtlNewService.GetEtlReport(vm.date, vm.timeBetween, vm.sTime, vm.eTime, vm.company, "N");
                    msg = reportResult.msg;

                    if (reportResult.status == Status.success)
                    {
                        var workbook = _downloadEtlNewService.GetEtlWorkbook(reportResult.Rows, false);
                        fileName = fileName.Replace("票", string.Format("{0}票", reportResult.Rows.Count));

                        handle = _downloads.Save(workbook);
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "DownloadEtlNewController.EtlExcel 發生錯誤");
                msg = ex.Message;
            }

            return Json(new { fileGuid = handle, fileName, msg = msg });
        }

        [UserAuthorize(Authority.DownloadEtlTax)]
        public ActionResult EtlErrorExcel(DownloadEtlViewModel vm)
        {
            var reportResult = _downloadEtlNewService.GetEtlReport(vm.date, vm.timeBetween, vm.sTime, vm.eTime, vm.company, string.Empty);
            var dataDate = Convert.ToDateTime(vm.date).ToString("yyyyMMdd");
            var workbook = _downloadEtlNewService.GetEtlWorkbook(reportResult.Rows, true);
            var fileName = string.Format("{0}-空運-無客戶-{1}票.xlsx", dataDate, reportResult.Rows.Count);

            var handle = _downloads.Save(workbook);

            return Json(new { fileGuid = handle, fileName, msg = reportResult.msg });
        }

        [UserAuthorize(Authority.DownloadEtlTax)]
        public ActionResult EtlSpecialDExcel(DownloadEtlViewModel vm)
        {
            var dataDate = Convert.ToDateTime(vm.date).ToString("yyyyMMdd");
            var handle = string.Empty;
            var fileName = _downloadEtlNewService.GetEtlSpecialFileName(dataDate, vm.timeBetween);

            var reportResult = new DownloadEtlNewReportResult();
            try
            {
                if (!string.IsNullOrEmpty(fileName))
                {
                    reportResult = _downloadEtlNewService.GetEtlReport(vm.date, vm.timeBetween, vm.sTime, vm.eTime, vm.company, "D");
                    if (reportResult.status == Status.success)
                    {
                        var workbook = _downloadEtlNewService.GetEtlSpecialWorkbook(reportResult.Rows);
                        fileName = fileName.Replace("票", string.Format("{0}票", reportResult.Rows.Count));

                        handle = _downloads.Save(workbook);
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "DownloadEtlNewController.EtlSpecialDExcel 發生錯誤");
                reportResult.msg = ex.Message;
            }

            return Json(new { fileGuid = handle, fileName, msg = reportResult.msg });
        }
    }
}
