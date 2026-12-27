using JETFTAX.Extensions;
using JETFTAX.Models;
using Service.EnumTax;
using Service.Models;
using Service.Models.SystemLog;
using Service.Services;
using Service.Services.SystemLog;
using JETFTAX.Infrastructure;
using System;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using static JETFTAX.Models.AccountViewModel;

namespace JETFTAX.Controllers
{
    public class AccountController : BaseController
    {
        // SSO 連結允許的最大時間差，超過 30 秒視為過期。
        private const int SsoTimestampToleranceSeconds = 30;
        private const string PasswordLogin = "帳號密碼";
        private const string SsoLoginMethod = "SSO";
        private readonly AccountService _accountService;
        private readonly MvcCurrentUser _currentUser;

        public AccountController(AccountService accountService, MvcCurrentUser currentUser)
        {
            _currentUser = currentUser;
            _accountService = accountService;
        }

        // GET: Account
        [AllowAnonymous]
        public ActionResult Login()
        {
#if DEBUG
            // DEBUG 自動登入 admin，不顯示登入頁
            SignInUser("admin", "admin");
            return RedirectToAction("Index", "LoginSuccess");
#else
            return View();
#endif
        }

        [AllowAnonymous]
        [HttpPost]
        public JsonResult Login(AccountViewModel vm)
        {
            ResponseModel resopnseModel = new ResponseModel();
#if DEBUG
            resopnseModel.status = Status.success;
            resopnseModel.msg = "";
            SignInUser("admin", "admin");
            return Json(resopnseModel);
#endif

            if (TempData["codeLogin"] == null || vm.code != TempData["codeLogin"].ToString())
            {
                WriteLoginLog(vm.account, PasswordLogin, "驗證碼錯誤");
                resopnseModel.status = Status.error;
                resopnseModel.msg = "驗證碼錯誤";
                return Json(resopnseModel);
            }

            if (vm.account == null || vm.password == null)
            {
                WriteLoginLog(vm.account, PasswordLogin, "帳號或密碼空白");
                resopnseModel.status = Status.error;
                resopnseModel.msg = "帳號或密碼未輸入";
                return Json(resopnseModel);
            }

            UserMasterModel model = _accountService.GetUserMaster(vm.account, vm.password);
            resopnseModel.status = model.Status;
            resopnseModel.msg = model.Msg;
            if (model.Status == Status.success)
            {
                SignInUser(model.Id, model.Name);
            }
            WriteLoginLog(vm.account, PasswordLogin, model.Status == Status.success ? null : $"登入失敗：{model.Msg}");
            return Json(resopnseModel);
        }

        /// <summary>
        /// 透過 URL 參數執行 SSO 登入，驗證成功後沿用既有 Session 登入流程。
        /// </summary>
        [AllowAnonymous]
        [HttpGet]
        public ActionResult SsoLogin(string userId, string timestamp, string sign)
        {
            // 三個必要參數缺一不可，否則直接回 400。
            if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(timestamp) || string.IsNullOrWhiteSpace(sign))
            {
                return CreateSsoErrorResult(userId, HttpStatusCode.BadRequest, "001", "缺少必要參數");
            }

            // 先做標準化，避免前後空白造成簽章與查詢不一致。
            var normalizedUserId = userId.Trim();
            var normalizedTimestamp = timestamp.Trim();
            var normalizedSign = sign.Trim();

            // timestamp 必須是 Unix Timestamp 秒數格式。
            if (!long.TryParse(normalizedTimestamp, NumberStyles.None, CultureInfo.InvariantCulture, out var requestTimestamp))
            {
                return CreateSsoErrorResult(userId, HttpStatusCode.BadRequest, "002", "Timestamp 格式錯誤");
            }

            // 依規格只接受 30 秒內的請求，避免舊連結被重放。
            var currentTimestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (currentTimestamp - requestTimestamp > SsoTimestampToleranceSeconds)
            {
                return CreateSsoErrorResult(userId, HttpStatusCode.Unauthorized, "003", "Timestamp 已過期");
            }

            // 使用相同規則重算簽章，與呼叫端帶入的 sign 做固定時間比對。
            var expectedSign = ComputeSsoSign(normalizedUserId, normalizedTimestamp);
            if (!FixedTimeEquals(normalizedSign, expectedSign))
            {
                return CreateSsoErrorResult(userId, HttpStatusCode.Unauthorized, "004", "Sign 驗證失敗");
            }

            // 簽章驗證通過後，再檢查 USER_MASTER 是否存在且為啟用狀態。
            var user = _accountService.GetActiveUserById(normalizedUserId);
            if (user.Status != Status.success)
            {
                return CreateSsoErrorResult(userId, HttpStatusCode.Forbidden, "005", "使用者不存在或不可登入");
            }

            // 直接沿用既有登入 Session 欄位，讓現有授權邏輯無須調整。
            SignInUser(user.Id, user.Name);
            WriteLoginLog(user.Id, SsoLoginMethod);
            return RedirectToAction("Index", "LoginSuccess");
        }


        [AllowAnonymous]
        public ActionResult LogOff()
        {
            if (_currentUser.IsAuthenticated) WriteLoginLog(_currentUser.UserId, "登出");
            _currentUser.SignOut();
            return RedirectToAction("Login", "Account");
        }

        /// <summary>記錄登入或登出；reason 有值表示失敗。不記錄密碼、驗證碼與簽章。</summary>
        private void WriteLoginLog(string userId, string method, string reason = null)
            => SystemLogWriter.WriteLogin(userId, method, Request.GetClientIpAddress(), reason);

        /// <summary>
        /// 統一寫入目前系統登入所需的 Session 欄位。
        /// </summary>
        private void SignInUser(string userId, string userName)
        {
            var authority = _accountService.GetAuthority(userId);

            _currentUser.SignIn(userId, userName, authority.Item1, authority.Item2);
        }

        /// <summary>
        /// 建立 SSO API 的錯誤回應格式與 HTTP 狀態碼，並記錄登入失敗。
        /// </summary>
        private ActionResult CreateSsoErrorResult(string userId, HttpStatusCode statusCode, string code, string message)
        {
            WriteLoginLog(userId, SsoLoginMethod, message);
            Response.StatusCode = (int)statusCode;
            return Json(new
            {
                code,
                message
            });
        }

        /// <summary>
        /// 依 userId 與 timestamp 組成原文，計算 HMACSHA256 小寫十六進位簽章。
        /// </summary>
        private static string ComputeSsoSign(string userId, string timestamp)
        {
            var secretKey = JetfSettings.SsoLoginSecretKey;
            var rawData = $"userId={userId}&timestamp={timestamp}";
            var secretBytes = Encoding.UTF8.GetBytes(secretKey);
            var rawDataBytes = Encoding.UTF8.GetBytes(rawData);

            using (var hmac = new HMACSHA256(secretBytes))
            {
                var hash = hmac.ComputeHash(rawDataBytes);
                var builder = new StringBuilder(hash.Length * 2);
                foreach (var item in hash)
                {
                    builder.Append(item.ToString("x2", CultureInfo.InvariantCulture));
                }

                return builder.ToString();
            }
        }

        /// <summary>
        /// 使用固定時間比對避免因字串提早中斷而洩漏簽章差異資訊。
        /// </summary>
        private static bool FixedTimeEquals(string left, string right)
        {
            if (left == null || right == null || left.Length != right.Length)
            {
                return false;
            }

            var diff = 0;
            for (var i = 0; i < left.Length; i++)
            {
                diff |= left[i] ^ right[i];
            }

            return diff == 0;
        }

        [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true, Inherited = true)]
        public class LoginFilter : Attribute, IAuthorizationFilter
        {
            public void OnAuthorization(AuthorizationFilterContext filterContext)
            {
                if (!filterContext.HttpContext.GetCurrentUser().IsAuthenticated)
                {
                    filterContext.Result = SessionAuthorizeFilter.CreateLoginRequiredResult(filterContext);
                    return;
                }
            }
        }

        //參考
        //https://sdwh.dev/posts/2020/06/ASPNET-MVC-Auth-POC/
        [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true, Inherited = true)]
        public class UserAuthorizeAttribute : Attribute, IAuthorizationFilter
        {
            private readonly Authority[] allowedroles;
            private const string UnauthorizedController = "AccessDenied";
            private const string UnauthorizedAction = "Index";
            public UserAuthorizeAttribute(params Authority[] roles)
            {
                this.allowedroles = roles;
            }

            public void OnAuthorization(AuthorizationFilterContext filterContext)
            {
                var currentUser = filterContext.HttpContext.GetCurrentUser();
                if (AuthorizationRules.AllowsAnonymous(filterContext) || allowedroles.Any(currentUser.HasAuthority))
                {
                    return;
                }

                if (!currentUser.IsAuthenticated)
                {
                    filterContext.Result = SessionAuthorizeFilter.CreateLoginRequiredResult(filterContext);
                    return;
                }

                RequestLogContext.SetOutcome(filterContext.HttpContext, SystemLogResults.NoPermission);
                filterContext.Result = new RedirectToRouteResult(
                    new RouteValueDictionary
                    {
                        { "controller", UnauthorizedController },
                        { "action", UnauthorizedAction }
                    });
            }
        }
    }
}
