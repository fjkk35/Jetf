using NLog;
using Service.Files;
using JETFTAX.Extensions;
using Service.EnumTax;
using Service.Extensions;
using Service.Models;
using Service.Services.ShipmentInboundWarehouseProcess;
using Service.Services.ShipmentInboundWarehouseProcess.Domain;
using System;
using System.IO;
using System.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class ShipmentInboundWarehouseProcessController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileStorageService _storage;
        private readonly ShipmentInboundWarehouseProcessService _service;

        public ShipmentInboundWarehouseProcessController(ShipmentInboundWarehouseProcessService service, FileStorageService storage)
        {
            _storage = storage;
            _service = service;
        }

        public ActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// 查詢資料
        /// </summary>
        [HttpPost]
        [UserAuthorize(Authority.ShipmentInboundWarehouseProcess)]
        public JsonResult SearchData(ShipmentInboundWarehouseProcessRequest request)
        {
            try
            {
                var result = _service.GetData(request);

                return Json(new
                {
                    Data = result
                });
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "查詢資料時發生錯誤");
                return Json(new
                {
                    error = ex.Message
                });
            }
        }

        /// <summary>
        /// 取得處理狀態清單
        /// </summary>
        [HttpGet]
        [UserAuthorize(Authority.ShipmentInboundWarehouseProcess)]
        public JsonResult GetWarehouseProcessTypeList()
        {
            var list = Enum.GetValues(typeof(WarehouseProcessType))
                .Cast<WarehouseProcessType>()
                .Where(item => item == WarehouseProcessType.PendingDisposal
                    || item == WarehouseProcessType.PendingReturn
                    || item == WarehouseProcessType.OnHold)
                .Select(item => new
                {
                    Value = (byte)item,
                    Text = item.ToDescription()
                }).ToList();

            return Json(list);
        }

        /// <summary>
        /// 更新處理狀態
        /// </summary>
        [HttpPost]
        [UserAuthorize(Authority.ShipmentInboundWarehouseProcess)]
        public JsonResult UpdateProcessType(ShipmentInboundWarehouseProcessUpdateRequest request)
        {
            try
            {
                _service.UpdateProcessType(request);

                return Json(new ResponseModel());
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "更新處理狀態時發生錯誤");
                return Json(new ResponseModel
                {
                    status = "error",
                    msg = ex.Message
                });
            }
        }

        /// <summary>
        /// 刪除處理狀態
        /// </summary>
        [HttpPost]
        [UserAuthorize(Authority.ShipmentInboundWarehouseProcess)]
        public JsonResult DeleteProcessType(int id)
        {
            try
            {
                _service.DeleteProcessType(id);

                return Json(new ResponseModel());
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "刪除處理狀態時發生錯誤");
                return Json(new ResponseModel
                {
                    status = "error",
                    msg = ex.Message
                });
            }
        }

        /// <summary>
        /// 批量上傳(Excel)：依單號更新倉庫處理狀態
        /// Excel 欄位：單號、處理狀態(中文)
        /// </summary>
        [HttpPost]
        [UserAuthorize(Authority.ShipmentInboundWarehouseProcess)]
        public JsonResult BatchUpload(IFormFile file)
        {
            ResponseModel resopnseModel = new ResponseModel();
            try
            {
                if (!file.HasContent())
                {
                    resopnseModel.status = Status.error;
                    resopnseModel.msg = "未選擇檔案";
                    return Json(resopnseModel);
                }

                var fileType = Path.GetExtension(file.FileName);
                if (fileType != ".xlsx")
                {
                    resopnseModel.status = Status.error;
                    resopnseModel.msg = "副檔名需為 xlsx";
                    return Json(resopnseModel);
                }

                var filePath = _storage.SaveUpload(file);

                resopnseModel = _service.BatchUpload(filePath);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "批量上傳時發生錯誤");
                resopnseModel.status = Status.error;
                resopnseModel.msg = ex.Message;
            }

            return Json(resopnseModel);
        }
    }
}