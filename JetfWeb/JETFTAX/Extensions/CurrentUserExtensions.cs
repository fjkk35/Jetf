using JETFTAX.Infrastructure;
using Service.Services;
using System;
using System.Web;

namespace JETFTAX.Extensions
{
    /// <summary>
    /// 讓 MVC 篩選器及 Razor 頁面透過當前要求取得唯讀的登入資訊。
    /// </summary>
    public static class CurrentUserExtensions
    {
        public static ICurrentUser GetCurrentUser(this HttpContextBase context)
        {
            return new MvcCurrentUser(context);
        }

        /// <summary>在要求尚未取得 Session 或正在處理錯誤時，記錄仍可使用預設帳號。</summary>
        public static string GetLogUserId(this HttpContextBase context)
        {
            try
            {
                var userId = context.GetCurrentUser().UserId;
                return string.IsNullOrWhiteSpace(userId) ? "Unknown" : userId.Trim();
            }
            catch (Exception ex) when (ex is HttpException || ex is InvalidOperationException)
            {
                return "Unknown";
            }
        }
    }
}
