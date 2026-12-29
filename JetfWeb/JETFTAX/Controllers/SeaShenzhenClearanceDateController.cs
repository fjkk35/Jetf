using Service.Files;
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
    /// 新遞輸入清關日期。
    /// </summary>
    [UserAuthorize(Authority.SeaShenzhenClearanceDate)]
    public class SeaShenzhenClearanceDateController : BaseController
    {
        private readonly FileDownloadService _downloads;
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();
        private readonly SeaShenzhenClearanceDateService _service;

        public SeaShenzhenClearanceDateController(SeaShenzhenClearanceDateService service, FileDownloadService downloads)
        {
            _downloads = downloads;
            _service = service;
        }

        /// <summary>顯示清關日期輸入頁。</summary>
        public ActionResult Index()
        {
            return View();
        }

        /// <summary>查詢各主號的清關日期。</summary>
        [HttpPost]
        public JsonResult SearchData(SeaShenzhenClearanceDateQueryRequest request)
        {
            if (!ModelState.IsValid || request == null)
            {
                return Json(new ResponseModel("查詢條件格式錯誤"));
            }

            try
            {
                return Json(_service.Search(request));
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "新遞清關日期查詢失敗");
                return Json(new ResponseModel("清關日期查詢失敗，請稍後再試"));
            }
        }

        /// <summary>將符合查詢條件的清關日期匯出，交由共用下載功能取檔。</summary>
        [HttpPost]
        public JsonResult ExportExcel(SeaShenzhenClearanceDateQueryRequest request)
        {
            if (!ModelState.IsValid || request == null)
            {
                return Json(new ResponseModel("查詢條件格式錯誤"));
            }

            try
            {
                var result = _service.ExportExcel(request);
                if (!result.IsSuccess)
                {
                    return Json(result);
                }

                var fileName = $"新遞清關日期_{DateTime.Now:yyyyMMddHHmmss}.xlsx";
                var fileGuid = _downloads.Save((byte[])result.ReturnObject);
                return Json(new ResponseModel(new { fileGuid, fileName }));
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "新遞清關日期匯出失敗");
                return Json(new ResponseModel("清關日期匯出失敗，請稍後再試"));
            }
        }

        /// <summary>填寫或修改清關日期，儲存時必須提供有效日期。</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult Update(string mainNumber, DateTime? clearanceDate, string version)
        {
            if (!ModelState.IsValid)
            {
                return Json(new ResponseModel("清關日期格式錯誤"));
            }
            if (!clearanceDate.HasValue)
            {
                return Json(new ResponseModel("清關日期不可空白"));
            }

            try
            {
                return Json(_service.Update(mainNumber, clearanceDate.Value, version));
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "新遞清關日期儲存失敗");
                return Json(new ResponseModel("清關日期儲存失敗，請重新查詢後再試"));
            }
        }
    }
}
