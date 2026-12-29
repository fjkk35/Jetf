using NLog;
using JETFTAX.Models.PdtScanCargoArrivalTime;
using Service.EnumTax;
using Service.Models;
using Service.Services.PdtScanCargoArrivalTime;
using Service.Services.PdtScanCargoArrivalTime.Domain;
using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class PdtScanCargoArrivalTimeController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly PdtScanCargoArrivalTimeService _service;

        public PdtScanCargoArrivalTimeController(PdtScanCargoArrivalTimeService service)
        {
            _service = service;
        }

        // GET: PdtScanCargoArrivalTime
        public ActionResult Index()
        {
            return View();
        }

        [HttpGet]
        public JsonResult GetDataTypeList()
        {
            try
            {
                var list = _service.GetDataTypeList();
                return Json(list);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "PdtScanCargoArrivalTimeController.GetDataTypeList 發生錯誤");
                return Json(new { error = ex.Message });
            }
        }

        [HttpGet]
        public JsonResult GetTransList()
        {
            try
            {
                var list = _service.GetTransList();
                return Json(list);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "PdtScanCargoArrivalTimeController.GetTransList 發生錯誤");
                return Json(new { error = ex.Message });
            }
        }

        [HttpPost]
        public JsonResult SearchData(PdtScanCargoArrivalTimeSearchVm vm)
        {
            try
            {
                var result = _service.Search(new PdtScanCargoArrivalTimeRequest
                {
                    StartTime = vm.StartTime,
                    EndTime = vm.EndTime,
                    TransNo = vm.TransNo,
                    DataType = vm.DataType
                });

                return Json(new { Data = result });
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "PdtScanCargoArrivalTimeController.SearchData 發生錯誤");
                return Json(new { error = ex.Message });
            }
        }

        [HttpPost]
        public JsonResult UpdateArrivalTime(PdtScanCargoArrivalTimeUpdateVm vm)
        {
            try
            {
                if (vm == null || !vm.ArrivalTime.HasValue)
                {
                    return Json(new { status = Status.error, msg = "請輸入交倉時間" });
                }

                var res = _service.UpdateArrivalTime(vm.ArrivalTime.Value, vm.TransName, vm.Ids ?? new List<string>());

                return Json(new { status = res.status, msg = res.msg, result = res.ReturnObject });
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "PdtScanCargoArrivalTimeController.UpdateArrivalTime 發生錯誤");
                return Json(new { status = Status.error, msg = ex.Message });
            }
        }
    }
}