using JETFTAX.Extensions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NLog;
using Service.EnumTax;
using Service.Files;
using Service.Models;
using Service.Services.SeaShenzhenBill;
using Service.Services.SeaShenzhenBill.Domain;
using System;
using System.IO;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    /// <summary>
    /// 新遞帳單。
    /// </summary>
    [UserAuthorize(Authority.SeaShenzhenBill)]
    public class SeaShenzhenBillController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly SeaShenzhenBillService _service;
        private readonly FileStorageService _storage;
        private readonly FileDownloadService _downloads;

        public SeaShenzhenBillController(SeaShenzhenBillService service, FileStorageService storage, FileDownloadService downloads)
        {
            _service = service;
            _storage = storage;
            _downloads = downloads;
        }

        /// <summary>
        /// 顯示新遞帳單頁面。
        /// </summary>
        public ActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// 下載上傳檔範例。
        /// </summary>
        [HttpGet]
        public ActionResult DownloadExample()
        {
            return SeaShenzhenBillExample.Create().ExcelDownload("新遞帳單_範例.xlsx");
        }

        /// <summary>
        /// 上傳新竹物流請款明細並產生帳單，交由共用下載功能取檔。
        /// </summary>
        [HttpPost]
        public JsonResult Upload(IFormFile file, DateTime? clearanceDateStart, DateTime? clearanceDateEnd)
        {
            if (!ModelState.IsValid || !clearanceDateStart.HasValue || !clearanceDateEnd.HasValue)
            {
                return Json(new ResponseModel("請選擇清關日期"));
            }

            if (clearanceDateStart.Value.Date > clearanceDateEnd.Value.Date)
            {
                return Json(new ResponseModel("清關日期起日不可晚於迄日"));
            }

            if (!file.HasContent())
            {
                return Json(new ResponseModel("未選擇檔案"));
            }

            if (!string.Equals(Path.GetExtension(file.FileName), ".xlsx", StringComparison.OrdinalIgnoreCase))
            {
                return Json(new ResponseModel("副檔名需為 xlsx"));
            }

            try
            {
                var result = _service.Upload(_storage.SaveUpload(file), clearanceDateStart.Value, clearanceDateEnd.Value);
                if (!result.IsSuccess)
                {
                    return Json(result);
                }

                var bill = (SeaShenzhenBillResult)result.ReturnObject;
                var fileName = $"新遞帳單_{clearanceDateStart:yyyyMMdd}-{clearanceDateEnd:yyyyMMdd}.xlsx";
                var fileGuid = _downloads.Save(bill.File);
                return Json(new ResponseModel(new { fileGuid, fileName, bill.Warnings })
                {
                    msg = $"成功上傳 {bill.InsertCount + bill.UpdateCount} 筆資料，新增 {bill.InsertCount} 筆，更新 {bill.UpdateCount} 筆"
                });
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "上傳新遞帳單時發生錯誤");
                return Json(new ResponseModel("上傳或產生帳單失敗，請確認檔案內容後再試"));
            }
        }
    }
}
