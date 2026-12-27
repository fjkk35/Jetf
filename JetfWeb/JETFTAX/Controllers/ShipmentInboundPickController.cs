using NLog;
using JETFTAX.Extensions;
using Service.EnumTax;
using Service.Extensions;
using Service.Services.ShipmentInboundPick;
using Service.Services.ShipmentInboundPick.Domain;
using System;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class ShipmentInboundPickController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly ShipmentInboundPickService _shipmentInboundPickService;

        public ShipmentInboundPickController(ShipmentInboundPickService shipmentInboundPickService)
        {
            _shipmentInboundPickService = shipmentInboundPickService;
        }

        [UserAuthorize(Authority.ShipmentInboundPick)]
        public ActionResult Index()
        {
            return View();
        }

        [HttpGet]
        [UserAuthorize(Authority.ShipmentInboundPick)]
        public JsonResult GetProcessTypeList()
        {
            var list = Enum.GetValues(typeof(ShipmentInboundProcessType))
                .Cast<ShipmentInboundProcessType>()
                .Select(item => new
                {
                    Value = (byte)item,
                    Text = item.ToDescription()
                }).ToList();

            return Json(list);
        }

        [HttpPost]
        [UserAuthorize(Authority.ShipmentInboundPick)]
        public JsonResult SearchData(ShipmentInboundPickRequest searchRequest)
        {
            try
            {
                var result = _shipmentInboundPickService.GetData(searchRequest);

                return Json(new
                {
                    Data = result
                });
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "ShipmentInboundPickController.SearchData 發生錯誤");
                return Json(new
                {
                    error = ex.Message
                });
            }
        }

        [HttpPost]
        [UserAuthorize(Authority.ShipmentInboundPick)]
        public ActionResult ExportExcel(ShipmentInboundPickRequest searchRequest)
        {
            try
            {
                var data = _shipmentInboundPickService.GetData(searchRequest);
                var excelData = _shipmentInboundPickService.ExportToExcel(data);

                var fileName = $"撿貨明細_{DateTime.Now:yyyyMMddHHmmss}.xlsx";
                return excelData.ExcelDownload(fileName);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "ShipmentInboundPickController.ExportExcel 發生錯誤");
                return Json(new
                {
                    error = ex.Message
                });
            }
        }
    }
}
