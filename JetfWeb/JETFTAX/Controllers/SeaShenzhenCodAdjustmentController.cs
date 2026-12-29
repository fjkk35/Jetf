using NLog;
using Service.EnumTax;
using Service.Models;
using Service.Services.SeaShenzhenOriginal;
using Service.Services.SeaShenzhenOriginal.Domain;
using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    /// <summary>
    /// 新遞代收金額調整。
    /// </summary>
    [UserAuthorize(Authority.SeaShenzhenCodAdjustment)]
    public class SeaShenzhenCodAdjustmentController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();
        private readonly SeaShenzhenCodAdjustmentService _service;

        /// <summary>
        /// 初始化新遞代收金額調整控制器。
        /// </summary>
        /// <param name="service">查詢託運原檔與調整到付款的服務。</param>
        public SeaShenzhenCodAdjustmentController(SeaShenzhenCodAdjustmentService service)
        {
            _service = service;
        }

        /// <summary>
        /// 顯示代收金額調整頁面。
        /// </summary>
        public ActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// 依完整託運單號查詢修改彈窗所需的資料。
        /// </summary>
        /// <param name="jetfSerial">託運單號。</param>
        /// <returns>包含目前到付款及原檔版本的查詢結果，或查詢失敗原因。</returns>
        [HttpPost]
        public JsonResult SearchData(string jetfSerial)
        {
            try
            {
                return Json(_service.Search(jetfSerial));
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "新遞代收金額調整查詢失敗");
                return Json(new ResponseModel("託運資料查詢失敗，請稍後再試"));
            }
        }

        /// <summary>
        /// 提交到付款調整，等待新竹物流回應及託運原檔寫入結果。
        /// </summary>
        /// <param name="request">託運資料識別資訊、查詢時的版本及新到付款。</param>
        /// <returns>調整結果。無法確認結果時，提示操作人員先核對傳送紀錄。</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> Update(SeaShenzhenCodAdjustmentRequest request)
        {
            if (!ModelState.IsValid)
            {
                return Json(new ResponseModel("調整資料格式錯誤，請重新查詢"));
            }

            try
            {
                return Json(await _service.UpdateAsync(request));
            }
            catch (Exception ex)
            {
                Logger.Error(ex, $"新遞代收金額調整異常，託運資料編號 {request?.Id}");
                return Json(new ResponseModel("無法確認調整結果，請先查核傳送紀錄及託運資料"));
            }
        }
    }
}
