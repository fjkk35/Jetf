using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;

namespace JETFTAX.Infrastructure
{
    /// <summary>以 <see cref="JetfJson"/> 的格式輸出 JSON。</summary>
    internal sealed class JetfJsonResult : JsonResult
    {
        public JetfJsonResult(object value) : base(value)
        {
        }

        public override Task ExecuteResultAsync(ActionContext context)
        {
            var response = context.HttpContext.Response;
            // 先完成轉換再寫出，轉換失敗時才能回傳錯誤。
            var json = JetfJson.Serialize(Value);
            response.ContentType = "application/json; charset=utf-8";
            return response.WriteAsync(json, context.HttpContext.RequestAborted);
        }
    }
}
