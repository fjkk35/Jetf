using NLog;
using Service.Files;
using JETFTAX.Extensions;
using Service.EnumTax;
using Service.Extensions;
using Service.Models;
using Service.Services.ShipmentInboundProcessStage;
using Service.Services.ShipmentInboundProcessStage.Domain;
using System;
using System.IO;
using System.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    /// <summary>
    /// 預先登記處理頁面的查詢與編輯控制器。
    /// </summary>
    public class ShipmentInboundProcessStageController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileStorageService _storage;
        private readonly ShipmentInboundProcessStageService _service;

        public ShipmentInboundProcessStageController(ShipmentInboundProcessStageService service, FileStorageService storage)
        {
            _storage = storage;
            _service = service;
        }

        public ActionResult Index()
        {
            return View();
        }

        [HttpPost]
        [UserAuthorize(Authority.ShipmentInboundProcess)]
        public JsonResult SearchData(ShipmentInboundProcessStageRequest request)
        {
            try
            {
                var result = _service.GetData(request);
                return Json(new
                {
                    Data = result.Data,
                    TotalCount = result.TotalCount
                });
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "ShipmentInboundProcessStageController.SearchData 發生錯誤");
                return Json(new
                {
                    error = ex.Message
                });
            }
        }

        [HttpGet]
        [UserAuthorize(Authority.ShipmentInboundProcess)]
        public JsonResult GetProcessTypeList()
        {
            var list = Enum.GetValues(typeof(ShipmentInboundProcessType))
                .Cast<ShipmentInboundProcessType>()
                .Select(item => new
                {
                    Value = (byte)item,
                    Text = item.ToDescription()
                })
                .ToList();

            return Json(list);
        }

        [HttpGet]
        [UserAuthorize(Authority.ShipmentInboundProcess)]
        public JsonResult GetProcessTransNoList()
        {
            var list = Enum.GetValues(typeof(ShipmentInboundProcessTransNo))
                .Cast<ShipmentInboundProcessTransNo>()
                .Select(item => new
                {
                    Value = (byte)item,
                    Text = item.ToDescription()
                })
                .ToList();

            return Json(list);
        }

        [HttpGet]
        [UserAuthorize(Authority.ShipmentInboundProcess)]
        public JsonResult GetFreightPayerNoList()
        {
            var list = Enum.GetValues(typeof(ShipmentInboundFreightPayerNo))
                .Cast<ShipmentInboundFreightPayerNo>()
                .Select(item => new
                {
                    Value = (byte)item,
                    Text = item.ToDescription()
                })
                .ToList();

            return Json(list);
        }

        [HttpGet]
        [UserAuthorize(Authority.ShipmentInboundProcess)]
        public JsonResult GetDetailById(int id)
        {
            try
            {
                return Json(_service.GetDetailById(id));
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "ShipmentInboundProcessStageController.GetDetailById 發生錯誤");
                return Json(new
                {
                    error = ex.Message
                });
            }
        }

        [HttpGet]
        [UserAuthorize(Authority.ShipmentInboundProcess)]
        public JsonResult GetAmountDetailByTrackingNo(string trackingNo)
        {
            try
            {
                return Json(_service.GetAmountDetailByTrackingNo(trackingNo));
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "ShipmentInboundProcessStageController.GetAmountDetailByTrackingNo 發生錯誤");
                return Json(new
                {
                    error = ex.Message
                });
            }
        }

        [HttpPost]
        [UserAuthorize(Authority.ShipmentInboundProcess)]
        public JsonResult SaveProcess(ShipmentInboundProcessStageSaveRequest request)
        {
            if (!ModelState.IsValid)
            {
                return Json(new ResponseModel("資料格式不正確，請確認金額為整數"));
            }

            try
            {
                var row = _service.SaveProcess(request);
                return Json(new ResponseModel(row));
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "ShipmentInboundProcessStageController.SaveProcess 發生錯誤");
                return Json(new ResponseModel
                {
                    status = Status.error,
                    msg = ex.Message
                });
            }
        }

        [HttpPost]
        [UserAuthorize(Authority.ShipmentInboundProcess)]
        public JsonResult BatchUploadReturnReason(IFormFile file)
        {
            var responseModel = new ResponseModel();

            try
            {
                if (!file.HasContent())
                {
                    responseModel.status = Status.error;
                    responseModel.msg = "未選擇檔案";
                    return Json(responseModel);
                }

                var fileType = Path.GetExtension(file.FileName);
                if (fileType != ".xlsx")
                {
                    responseModel.status = Status.error;
                    responseModel.msg = "副檔名需為 xlsx";
                    return Json(responseModel);
                }

                var filePath = _storage.SaveUpload(file);

                responseModel = _service.BatchUploadReturnReason(filePath);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "ShipmentInboundProcessStageController.BatchUploadReturnReason 發生錯誤");
                responseModel.status = Status.error;
                responseModel.msg = ex.Message;
            }

            return Json(responseModel);
        }
    }
}
