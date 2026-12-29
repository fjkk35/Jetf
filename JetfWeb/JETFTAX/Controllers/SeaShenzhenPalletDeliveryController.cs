using NLog;
using Service.EnumTax;
using Service.Models;
using Service.Services.SeaShenzhenOriginal;
using Service.Services.SeaShenzhenOriginal.Domain;
using System;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    /// <summary>
    /// 新增新遞轉棧板配送控制器：新增、修改轉棧板配送與查詢輸入紀錄。
    /// </summary>
    public class SeaShenzhenPalletDeliveryController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly SeaShenzhenPalletDeliveryService _seaShenzhenPalletDeliveryService;

        public SeaShenzhenPalletDeliveryController(SeaShenzhenPalletDeliveryService seaShenzhenPalletDeliveryService)
        {
            _seaShenzhenPalletDeliveryService = seaShenzhenPalletDeliveryService;
        }

        [UserAuthorize(Authority.SeaShenzhenPalletDelivery)]
        public ActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// 依輸入日期區間及派送單號查詢轉棧板配送輸入紀錄。
        /// </summary>
        [HttpPost]
        [UserAuthorize(Authority.SeaShenzhenPalletDelivery)]
        public JsonResult SearchData(SeaShenzhenPalletDeliveryQueryRequest request)
        {
            try
            {
                var result = _seaShenzhenPalletDeliveryService.GetData(request);

                return Json(new
                {
                    Data = result.Data,
                    TotalCount = result.TotalCount
                });
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "依輸入日期區間及派送單號查詢轉棧板配送輸入紀錄時發生錯誤");
                return Json(new
                {
                    error = ex.Message
                });
            }
        }

        /// <summary>
        /// 新增一筆轉棧板配送。
        /// </summary>
        [HttpPost]
        [UserAuthorize(Authority.SeaShenzhenPalletDelivery)]
        public JsonResult Create(SeaShenzhenPalletDeliveryCreateRequest request)
        {
            try
            {
                return Json(_seaShenzhenPalletDeliveryService.Create(request));
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "新增一筆轉棧板配送時發生錯誤");
                return Json(new ResponseModel($"新增失敗：{ex.Message}"));
            }
        }

        /// <summary>
        /// 修改一筆轉棧板配送。
        /// </summary>
        [HttpPost]
        [UserAuthorize(Authority.SeaShenzhenPalletDelivery)]
        public JsonResult Update(SeaShenzhenPalletDeliveryUpdateRequest request)
        {
            try
            {
                return Json(_seaShenzhenPalletDeliveryService.Update(request));
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "修改一筆轉棧板配送時發生錯誤");
                return Json(new ResponseModel($"修改失敗：{ex.Message}"));
            }
        }
    }
}
