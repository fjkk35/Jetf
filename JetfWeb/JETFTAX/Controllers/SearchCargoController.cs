using NLog;
using Service.Files;
using JETFTAX.Extensions;
using Service.EnumTax;
using Service.Extensions;
using Service.Models;
using Service.Services;
using Service.Services.SearchCargo;
using Service.Services.SearchCargo.Domain;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class SearchCargoController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileStorageService _storage;
        private readonly ICurrentUser _currentUser;
        private readonly SearchCargoService _searchCargoService;

        public SearchCargoController(SearchCargoService searchCargoService, ICurrentUser currentUser, FileStorageService storage)
        {
            _storage = storage;
            _currentUser = currentUser;
            _searchCargoService = searchCargoService;
        }

        // GET: SearchCargo
        [UserAuthorize(Authority.SearchCargo)]
        public ActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// 查詢貨況列表
        /// </summary>
        [HttpPost]
        [UserAuthorize(Authority.SearchCargo)]
        public JsonResult SearchData(SearchCargoRequest request)
        {
            try
            {
                var result = _searchCargoService.SearchCargo(request);
                return Json(new { success = true, data = result });
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "查詢貨況列表時發生錯誤");
                return Json(new { success = false, error = ex.GetUserMessage() });
            }
        }

        /// <summary>
        /// 取得貨況明細
        /// </summary>
        [HttpGet]
        [UserAuthorize(Authority.SearchCargo)]
        public ActionResult Detail(string id, string source)
        {
            return View();
        }

        /// <summary>
        /// 取得貨況明細資料
        /// </summary>
        [HttpPost]
        [UserAuthorize(Authority.SearchCargo)]
        public JsonResult GetDetail(string id, string source)
        {
            try
            {
                var detail = _searchCargoService.GetCargoDetail(source, id, Request.GetClientIpAddress());

                if (detail == null)
                {
                    return Json(new { success = false, error = "查無資料" });
                }

                return Json(new { success = true, data = detail });
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "取得貨況明細資料時發生錯誤");
                return Json(new { success = false, error = ex.GetUserMessage() });
            }
        }

        /// <summary>
        /// 取得處置說明列表
        /// </summary>
        [HttpPost]
        [UserAuthorize(Authority.SearchCargo)]
        public JsonResult GetProcessList(string dlv_inv)
        {
            try
            {
                var list = _searchCargoService.GetProcess(dlv_inv);

                return Json(new { success = true, data = list });
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "取得處置說明列表時發生錯誤");
                return Json(new { success = false, error = ex.GetUserMessage() });
            }
        }

        /// <summary>
        /// 新增處置說明
        /// </summary>
        [HttpPost]
        [UserAuthorize(Authority.SearchCargo)]
        public JsonResult AddProcess(IFormFile file, string dlv_inv, string process_type, string remark)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(remark))
                {
                    return Json(new { status = Status.error, msg = "請輸入處置說明" });
                }

                var model = new ProcessModel()
                {
                    Dlv_Inv = dlv_inv,
                    Process_Type = process_type,
                    DataDate = DateTime.Now.ToString("yyyyMMdd"),
                    Remark = remark,
                    User_Id = _currentUser.UserId
                };

                if (file.HasContent())
                {
                    var filePath = _storage.SaveAttachment(file.GetUploadStream(), file.FileName);
                    model.FileName = file.FileName;
                    model.FilePath = filePath;
                }

                var result = _searchCargoService.InsertProcess(model);
                return Json(result);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "新增處置說明時發生錯誤");
                return Json(new { status = Status.error, msg = ex.GetUserMessage() });
            }
        }

        /// <summary>
        /// 處置說明結案
        /// </summary>
        [HttpPost]
        [UserAuthorize(Authority.SearchCargo)]
        public JsonResult FinishProcess(string dlv_inv)
        {
            try
            {
                var result = _searchCargoService.FinishProcess(dlv_inv, _currentUser.UserId);
                return Json(result);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "處置說明結案時發生錯誤");
                return Json(new { status = Status.error, msg = ex.GetUserMessage() });
            }
        }

        /// <summary>
        /// 刪除處置說明
        /// </summary>
        [HttpPost]
        [UserAuthorize(Authority.SearchCargo)]
        public JsonResult DeleteProcess(string id)
        {
            try
            {
                var result = _searchCargoService.DeleteProcess(id, _currentUser.UserId);
                return Json(result);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "刪除處置說明時發生錯誤");
                return Json(new { status = Status.error, msg = ex.GetUserMessage() });
            }
        }

        /// <summary>
        /// 取得貨況查詢紀錄
        /// </summary>
        [HttpPost]
        [UserAuthorize(Authority.SearchCargo)]
        public JsonResult GetLogCargoStatus(string dlv_inv)
        {
            try
            {
                var list = _searchCargoService.GetLogCargoStatus(dlv_inv);
                return Json(new { success = true, data = list });
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "取得貨況查詢紀錄時發生錯誤");
                return Json(new { success = false, error = ex.GetUserMessage() });
            }
        }

        /// <summary>
        /// 取得通關袋號明細
        /// </summary>
        [HttpPost]
        [UserAuthorize(Authority.SearchCargo)]
        public JsonResult GetCargoTargetBagNumber(string bagNumber)
        {
            try
            {
                var list = _searchCargoService.GetCargoTargetBagNumber(bagNumber);
                return Json(new { success = true, data = list });
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "取得通關袋號明細時發生錯誤");
                return Json(new { success = false, error = ex.GetUserMessage() });
            }
        }

        /// <summary>
        /// 取得通關分提單號明細
        /// </summary>
        [HttpPost]
        [UserAuthorize(Authority.SearchCargo)]
        public JsonResult GetCargoTargetTrackingNo(string bagNumber)
        {
            try
            {
                var list = _searchCargoService.GetCargoTargetTrackingNo(bagNumber);
                return Json(new { success = true, data = list });
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "取得通關分提單號明細時發生錯誤");
                return Json(new { success = false, error = ex.GetUserMessage() });
            }
        }

        /// <summary>
        /// 取得速派新遞貨號資料
        /// </summary>
        [HttpPost]
        [UserAuthorize(Authority.SearchCargo)]
        public JsonResult GetShenzhenCargoByTrackingNo(string trackingNo)
        {
            try
            {
                var list = _searchCargoService.GetShenzhenCargoByTrackingNo(trackingNo);
                return Json(new { success = true, data = list });
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "取得速派新遞貨號資料時發生錯誤");
                return Json(new { success = false, error = ex.GetUserMessage() });
            }
        }
    }
}