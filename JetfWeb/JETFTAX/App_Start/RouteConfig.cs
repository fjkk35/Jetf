using JETFTAX.Hubs;
using JETFTAX.Infrastructure;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using System;

namespace JETFTAX
{
    internal static class RouteConfig
    {
        public static void RegisterRoutes(IEndpointRouteBuilder routes)
        {
            foreach (var path in BundleConfig.Bundles.Keys)
            {
                routes.MapGet(path.Substring(1), (HttpContext context, StaticAssets assets) =>
                {
                    // 網址帶有內容雜湊，內容更新時網址會跟著改變。
                    context.Response.Headers.CacheControl = "public, max-age=31536000";
                    var isScript = path.StartsWith("~/bundles/", StringComparison.OrdinalIgnoreCase);
                    return Results.Bytes(assets.GetBundle(path).Content, isScript ? "text/javascript; charset=utf-8" : "text/css; charset=utf-8");
                });
            }

            routes.MapHub<MainHub>("/signalr/main");

            // 提供規格要求的固定入口 /login/sso。
            routes.MapControllerRoute("LoginSso", "login/sso", new { controller = "Account", action = "SsoLogin" });
            routes.MapControllerRoute("Default", "{controller=Account}/{action=Login}/{id?}");
        }
    }
}
