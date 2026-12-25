using System.Web.Mvc;

namespace JETFTAX.Infrastructure
{
    /// <summary>登入與權限篩選器共用的判斷。</summary>
    internal static class AuthorizationRules
    {
        /// <summary>Action 或 Controller 標示 AllowAnonymous 時，不檢查登入與權限。</summary>
        public static bool AllowsAnonymous(AuthorizationContext context)
        {
            var action = context.ActionDescriptor;
            return action.IsDefined(typeof(AllowAnonymousAttribute), true) ||
                   action.ControllerDescriptor.IsDefined(typeof(AllowAnonymousAttribute), true);
        }
    }
}
