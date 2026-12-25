using JETFTAX.Extensions;
using Microsoft.AspNetCore.Http;
using NLog;
using System;
using System.Threading.Tasks;

namespace JETFTAX.Infrastructure
{
    /// <summary>設定紀錄檔使用的登入帳號，並記錄未處理的例外。</summary>
    internal sealed class RequestLogMiddleware
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();
        private readonly RequestDelegate _next;

        public RequestLogMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            MappedDiagnosticsLogicalContext.Set("userId", context.GetLogUserId());
            try
            {
                await _next(context);
            }
            catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
            {
                // 使用者已離開頁面，不需要回應或記錄錯誤。
            }
            catch (Exception ex)
            {
                Logger.Error(ex, $"Unhandled_Exception[Error] - [{context.Request.Method}] {context.Request.GetPath()}");
                throw;
            }
            finally
            {
                MappedDiagnosticsLogicalContext.Remove("userId");
            }
        }
    }
}
