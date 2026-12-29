using NLog;
using Service.EnumTax;
using Service.Models;
using Service.Services;
using Service.Services.ReconciliationCustomer;
using Service.Services.ReconciliationCustomer.Domain;
using System;
using System.Threading;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    /// <summary>
    /// 客戶銷帳功能。
    /// </summary>
    public sealed class ReconciliationCustomerController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly ICurrentUser _currentUser;
        private readonly ReconciliationCustomerService _service;
        private static readonly SemaphoreSlim ConfirmSemaphore =
            new SemaphoreSlim(1, 1);
        private static string ConfirmExecutingUserId = string.Empty;

        /// <summary>
        /// 建立客戶銷帳控制器。
        /// </summary>
        /// <param name="service">客戶銷帳服務。</param>
        /// <param name="currentUser">目前登入者資訊。</param>
        public ReconciliationCustomerController(ReconciliationCustomerService service, ICurrentUser currentUser)
        {
            _currentUser = currentUser;
            _service = service;
        }

        /// <summary>
        /// 顯示客戶銷帳頁面。
        /// </summary>
        /// <returns>客戶銷帳頁面。</returns>
        [UserAuthorize(Authority.ReconciliationCustomer)]
        public ActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// 查詢客戶應收金額。
        /// </summary>
        /// <param name="request">查詢條件。</param>
        /// <returns>應收金額合計。</returns>
        [HttpPost]
        [UserAuthorize(Authority.ReconciliationCustomer)]
        public JsonResult Search(ReconciliationCustomerQueryRequest request)
        {
            try
            {
                return Json(new ResponseModel(_service.Search(request)));
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "查詢客戶應收金額時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 取得客戶及客戶群組選項。
        /// </summary>
        /// <returns>共用客戶選擇資料。</returns>
        [HttpGet]
        [UserAuthorize(Authority.ReconciliationCustomer)]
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
        /// 確認客戶銷帳。
        /// </summary>
        /// <param name="request">銷帳條件與輸入金額。</param>
        /// <returns>銷帳執行結果。</returns>
        [HttpPost]
        [UserAuthorize(Authority.ReconciliationCustomer)]
        public JsonResult Confirm(ReconciliationCustomerConfirmRequest request)
        {
            var responseModel = new ResponseModel();
            if (!ConfirmSemaphore.Wait(0))
            {
                responseModel.status = Status.error;
                responseModel.msg =
                    $"[{ConfirmExecutingUserId}]正在執行客戶銷帳，請等待執行完成後再試";
                return Json(responseModel);
            }

            try
            {
                ConfirmExecutingUserId = _currentUser.UserId;
                return Json(new ResponseModel(_service.Confirm(request)));
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "確認客戶銷帳時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
            finally
            {
                ConfirmExecutingUserId = string.Empty;
                ConfirmSemaphore.Release();
            }
        }
    }
}
