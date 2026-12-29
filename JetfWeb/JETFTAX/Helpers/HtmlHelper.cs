using JETFTAX.Infrastructure;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.DependencyInjection;

namespace JETFTAX
{
    /// <summary>載入 CSS 或 JS，網址加上檔案內容雜湊，更新後瀏覽器會重新下載。</summary>
    public static class AssetVersioning
    {
        public static IHtmlContent Script(this IHtmlHelper html, string src)
            => html.ViewContext.HttpContext.RequestServices.GetRequiredService<ScriptRenderer>().RenderVersioned(src);

        public static IHtmlContent Css(this IHtmlHelper html, string href)
            => html.ViewContext.HttpContext.RequestServices.GetRequiredService<StyleRenderer>().RenderVersioned(href);
    }
}
