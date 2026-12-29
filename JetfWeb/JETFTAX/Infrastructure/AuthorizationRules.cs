using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;

namespace JETFTAX.Infrastructure
{
    /// <summary>登入與權限篩選器共用的判斷。</summary>
    internal static class AuthorizationRules
    {
        /// <summary>Action 或 Controller 標示 AllowAnonymous 時，不檢查登入與權限。</summary>
        public static bool AllowsAnonymous(AuthorizationFilterContext context)
        {
            var action = (ControllerActionDescriptor)context.ActionDescriptor;
            return action.MethodInfo.IsDefined(typeof(AllowAnonymousAttribute), true) ||
                   action.ControllerTypeInfo.IsDefined(typeof(AllowAnonymousAttribute), true);
        }
    }
}
