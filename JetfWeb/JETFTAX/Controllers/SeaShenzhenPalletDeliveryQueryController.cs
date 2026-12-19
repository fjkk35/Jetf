using Service.Files;
using Service.EnumTax;
using Service.Services.SeaShenzhenOriginal;
using Service.Services.SeaShenzhenOriginal.Domain;
using System;
using System.Web.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    /// <summary>
    /// 新遞貨件轉棧板配送查詢控制器。
    /// </summary>
    public class SeaShenzhenPalletDeliveryQueryController : Controller
    {
        private readonly FileDownloadService _downloads;
        private readonly SeaShenzhenPalletDeliveryService _seaShenzhenPalletDeliveryService;

        public SeaShenzhenPalletDeliveryQueryController(
            SeaShenzhenPalletDeliveryService seaShenzhenPalletDeliveryService,
            FileDownloadService downloads)
        {
            _downloads = downloads;
            _seaShenzhenPalletDeliveryService = seaShenzhenPalletDeliveryService;
        }

        [UserAuthorize(Authority.SeaShenzhenPalletDeliveryQuery)]
        public ActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// 依多筆託運單號查詢貨件轉棧板配送資料。
        /// </summary>
        [HttpPost]
        [UserAuthorize(Authority.SeaShenzhenPalletDeliveryQuery)]
        public JsonResult SearchData(SeaShenzhenPalletDeliveryShipmentQueryRequest request)
        {
            try
            {
                var result = _seaShenzhenPalletDeliveryService.GetShipmentData(request);

                return Json(new
                {
                    Data = result.Data,
                    TotalCount = result.TotalCount
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    error = ex.Message
                }, JsonRequestBehavior.AllowGet);
            }
        }

        /// <summary>
        /// 匯出貨件轉棧板配送查詢結果。
        /// </summary>
        [HttpPost]
        [UserAuthorize(Authority.SeaShenzhenPalletDeliveryQuery)]
        public JsonResult ExportExcel(SeaShenzhenPalletDeliveryShipmentQueryRequest request)
        {
            try
            {
                var fileBytes = _seaShenzhenPalletDeliveryService.ExportShipmentExcel(request);
                var fileName = $"貨件轉棧板配送查詢_{DateTime.Now:yyyyMMddHHmmss}.xlsx";

                var fileGuid = _downloads.Save(fileBytes);

                return Json(new
                {
                    fileGuid,
                    fileName,
                    msg = string.Empty
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    fileGuid = string.Empty,
                    fileName = string.Empty,
                    msg = ex.Message
                }, JsonRequestBehavior.AllowGet);
            }
        }
    }
}
