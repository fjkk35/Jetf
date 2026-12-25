using System.Text;
using System.Threading;
using System.Web.Mvc;

namespace JETFTAX.Controllers
{
    /// <summary>
    /// 全站 Controller 的共同基底。回應格式與 ASP.NET 版本相關的寫法集中在這裡，各 Controller 不直接使用。
    /// </summary>
    public abstract class BaseController : Controller
    {
        /// <summary>使用者中斷連線時取消，供耗時的工作提早結束。</summary>
        protected CancellationToken RequestAborted => Response.ClientDisconnectedToken;

        /// <summary>
        /// 全部 JSON 回應的共同設定：允許 GET 要求，且不限制內容長度。各 Action 直接呼叫 Json(data) 即可。
        /// </summary>
        protected override JsonResult Json(object data, string contentType, Encoding contentEncoding, JsonRequestBehavior behavior)
        {
            return new JsonResult
            {
                Data = data,
                ContentType = contentType,
                ContentEncoding = contentEncoding,
                JsonRequestBehavior = JsonRequestBehavior.AllowGet,
                MaxJsonLength = int.MaxValue
            };
        }

        /// <summary>在瀏覽器內直接開啟 PDF，不另存檔案。</summary>
        protected ActionResult InlinePdf(byte[] content, string fileName)
        {
            Response.AppendHeader("Content-Disposition", $"inline; filename={fileName};");
            return File(content, "application/pdf");
        }

        /// <summary>回傳錯誤狀態碼與文字訊息，不使用 IIS 的錯誤頁。</summary>
        protected ActionResult ErrorContent(int statusCode, string message)
        {
            Response.StatusCode = statusCode;
            Response.TrySkipIisCustomErrors = true;
            return Content(message);
        }
    }
}
