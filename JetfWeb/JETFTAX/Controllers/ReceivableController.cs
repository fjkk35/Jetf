using NLog;
using Service.Files;
using Service.EnumTax;
using Service.Models;
using Service.Services.Receivable;
using Service.Services.Receivable.Domain;
using System;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    /// <summary>
    /// 應收未收明細功能。
    /// </summary>
    public sealed class ReceivableController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileDownloadService _downloads;
        private readonly ReceivableService _service;

        /// <summary>
        /// 建立應收未收明細控制器。
        /// </summary>
        /// <param name="service">應收未收明細服務。</param>
        /// <param name="downloads">一次性下載服務。</param>
        public ReceivableController(ReceivableService service, FileDownloadService downloads)
        {
            _downloads = downloads;
            _service = service;
        }

        /// <summary>
        /// 顯示應收未收明細查詢頁。
        /// </summary>
        /// <returns>查詢頁面。</returns>
        [UserAuthorize(Authority.Receivable)]
        public ActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// 分頁查詢應收未收明細。
        /// </summary>
        /// <param name="request">查詢條件。</param>
        /// <returns>查詢結果。</returns>
        [HttpPost]
        [UserAuthorize(Authority.Receivable)]
        public JsonResult Search(ReceivableQueryRequest request)
        {
            try
            {
                return Json(new ResponseModel(_service.Search(request)));
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "分頁查詢應收未收明細時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 修改應收未收明細金額及未回收原因。
        /// </summary>
        /// <param name="request">修改內容。</param>
        /// <returns>修改結果。</returns>
        [HttpPost]
        [UserAuthorize(Authority.Receivable)]
        public JsonResult Update(ReceivableEditRequest request)
        {
            try
            {
                return Json(new ResponseModel(_service.Update(request)));
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "修改應收未收明細金額及未回收原因時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 取得客戶及客戶群組選項。
        /// </summary>
        /// <returns>客戶選擇彈窗資料。</returns>
        [HttpGet]
        [UserAuthorize(Authority.Receivable)]
        public JsonResult GetCustomerSelectionOptions()
        {
            try
            {
                return Json(
                    new ResponseModel(_service.GetCustomerSelectionOptions()));
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "取得客戶及客戶群組選項時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 匯出符合條件的全部應收未收明細。
        /// </summary>
        /// <param name="request">查詢條件。</param>
        /// <returns>Excel 檔案下載識別資訊。</returns>
        [HttpPost]
        [UserAuthorize(Authority.Receivable)]
        public JsonResult ExportExcel(ReceivableQueryRequest request)
        {
            try
            {
                var fileBytes = _service.ExportExcel(request);
                var fileName = $"應收未收明細_{DateTime.Now:yyyyMMddHHmmss}.xlsx";
                var handle = _downloads.Save(fileBytes);

                return Json(new
                {
                    fileGuid = handle,
                    fileName,
                    msg = string.Empty
                });
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "匯出符合條件的全部應收未收明細時發生錯誤");
                return Json(new
                {
                    fileGuid = string.Empty,
                    fileName = string.Empty,
                    msg = ex.Message
                });
            }
        }
    }
}
