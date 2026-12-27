using JETFTAX.Extensions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Service.Models.SystemLog;

namespace JETFTAX.Infrastructure
{
    /// <summary>
    /// Ensures MVC actions have a logged-in user session.
    /// </summary>
    public sealed class SessionAuthorizeFilter : IAuthorizationFilter
    {
        private const string LoginPath = "/Account/Login";

        public void OnAuthorization(AuthorizationFilterContext filterContext)
        {
            if (AuthorizationRules.AllowsAnonymous(filterContext) || filterContext.HttpContext.GetCurrentUser().IsAuthenticated)
            {
                return;
            }

            filterContext.Result = CreateLoginRequiredResult(filterContext);
        }

        /// <summary>頁面要求導向登入頁；AJAX 要求回傳 401 與登入網址，由前端導向。</summary>
        public static ActionResult CreateLoginRequiredResult(AuthorizationFilterContext filterContext)
        {
            RequestLogContext.SetOutcome(filterContext.HttpContext, SystemLogResults.NotSignedIn);
            var request = filterContext.HttpContext.Request;
            var loginUrl = $"{request.PathBase}{LoginPath}";
            if (!request.IsAjaxRequest())
            {
                return new RedirectResult(loginUrl);
            }

            filterContext.HttpContext.Response.StatusCode = StatusCodes.Status401Unauthorized;
            filterContext.HttpContext.Response.Headers["X-Login-Redirect"] = loginUrl;
            return new JetfJsonResult(new
            {
                Success = false,
                Message = "登入逾時，請重新登入。",
                Redirect = loginUrl,
                data = "[]",
            });
        }
    }
}
