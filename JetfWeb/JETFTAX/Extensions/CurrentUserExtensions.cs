using JETFTAX.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Service.Services;
using System;

namespace JETFTAX.Extensions
{
    /// <summary>
    /// 讓 MVC 篩選器及 Razor 頁面透過當前要求取得唯讀的登入資訊。
    /// </summary>
    public static class CurrentUserExtensions
    {
        public static ICurrentUser GetCurrentUser(this HttpContext context)
        {
            return new MvcCurrentUser(context);
        }

        /// <summary>沒有網站要求或尚未啟用 Session 時為 null。</summary>
        internal static ISession GetSession(this HttpContext context) => context?.Features.Get<ISessionFeature>()?.Session;

        /// <summary>在要求尚未取得 Session 或正在處理錯誤時，記錄仍可使用預設帳號。</summary>
        public static string GetLogUserId(this HttpContext context)
        {
            try
            {
                var userId = context.GetCurrentUser().UserId;
                return string.IsNullOrWhiteSpace(userId) ? "Unknown" : userId.Trim();
            }
            catch (InvalidOperationException)
            {
                return "Unknown";
            }
        }
    }
}
