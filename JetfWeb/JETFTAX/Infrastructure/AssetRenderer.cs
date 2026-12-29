using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Http;
using System.Linq;

namespace JETFTAX.Infrastructure
{
    /// <summary>產生載入 JS 或 CSS 的標籤，網址會包含網站所在的子目錄。</summary>
    public abstract class AssetRenderer
    {
        private readonly StaticAssets _assets;
        private readonly IHttpContextAccessor _context;

        protected AssetRenderer(StaticAssets assets, IHttpContextAccessor context)
        {
            _assets = assets;
            _context = context;
        }

        /// <summary>載入合併檔或單一檔案。</summary>
        public IHtmlContent Render(string path) => new HtmlString(string.Join("\r\n", _assets.Urls(path).Select(url => Tag(Absolute(url)))));

        /// <summary>載入單一檔案，網址加上內容雜湊。</summary>
        public IHtmlContent RenderVersioned(string path) => new HtmlString(Tag(Absolute(_assets.Versioned(path))));

        protected abstract string Tag(string url);

        private string Absolute(string path) => $"{_context.HttpContext?.Request.PathBase}{path.Substring(1)}";
    }
}
