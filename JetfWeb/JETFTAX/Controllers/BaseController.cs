using JETFTAX.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using System.Threading;

namespace JETFTAX.Controllers
{
    /// <summary>
    /// 全站 Controller 的共同基底。回應格式與 ASP.NET 版本相關的寫法集中在這裡，各 Controller 不直接使用。
    /// </summary>
    public abstract class BaseController : Controller
    {
        /// <summary>使用者中斷連線時取消，供耗時的工作提早結束。</summary>
        protected CancellationToken RequestAborted => HttpContext.RequestAborted;

        /// <summary>
        /// 全部 JSON 回應的共同設定，格式見 <see cref="JetfJson"/>。各 Action 直接呼叫 Json(data) 即可。
        /// </summary>
        [NonAction]
        public override JsonResult Json(object data) => new JetfJsonResult(data);

        /// <summary>在瀏覽器內直接開啟 PDF，不另存檔案。</summary>
        protected ActionResult InlinePdf(byte[] content, string fileName)
        {
            var disposition = new ContentDispositionHeaderValue("inline");
            disposition.SetHttpFileName(fileName);
            Response.Headers.ContentDisposition = disposition.ToString();
            return File(content, "application/pdf");
        }

        /// <summary>回傳錯誤狀態碼與文字訊息。</summary>
        protected ActionResult ErrorContent(int statusCode, string message)
        {
            Response.StatusCode = statusCode;
            return Content(message);
        }
    }
}
