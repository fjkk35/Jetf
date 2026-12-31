using JETFTAX.Extensions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Controllers;
using NLog;
using Service.Models.SystemLog;
using Service.Services.SystemLog;
using System;
using System.Diagnostics;
using System.Threading.Tasks;

namespace JETFTAX.Infrastructure
{
    /// <summary>設定紀錄檔使用的登入帳號，記錄未處理的例外，並在要求結束時寫入一筆系統紀錄。</summary>
    internal sealed class RequestLogMiddleware
    {
        private const string AnonymousUser = "Unknown";
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();
        private readonly RequestDelegate _next;

        public RequestLogMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var userId = context.GetLogUserId();
            MappedDiagnosticsLogicalContext.Set("userId", userId);
            var scope = new SystemLogScope { User = userId == AnonymousUser ? null : userId, Path = context.Request.GetPath() };
            using var _ = SystemLogWriter.Begin(scope);
            var stopwatch = Stopwatch.StartNew();
            try
            {
                await _next(context);
                WriteRequest(context, scope, stopwatch, RequestLogContext.GetOutcome(context, scope), context.Response.StatusCode);
            }
            catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
            {
                // 使用者已離開頁面，不需要回應或記錄錯誤。
                WriteRequest(context, scope, stopwatch, RequestLogContext.GetAbortedOutcome(context, scope), null);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, $"Unhandled_Exception[Error] - [{context.Request.Method}] {context.Request.GetPath()}");
                WriteRequest(context, scope, stopwatch, (SystemLogResults.Error, null), StatusCodes.Status500InternalServerError);
                throw;
            }
            finally
            {
                RunningOperations.Remove(scope);
                MappedDiagnosticsLogicalContext.Remove("userId");
            }
        }

        /// <summary>只記錄系統功能與找不到的網址，不記錄靜態檔、即時通知與排程管理頁面。</summary>
        private static void WriteRequest(HttpContext context, SystemLogScope scope, Stopwatch stopwatch, (string Result, string Message) outcome, int? status)
        {
            var isAction = context.GetEndpoint()?.Metadata.GetMetadata<ControllerActionDescriptor>() != null;
            if (!isAction && status != StatusCodes.Status404NotFound) return;

            if (scope.User == null)
            {
                // 登入的要求開始時還沒有帳號。
                var userId = context.GetLogUserId();
                if (userId != AnonymousUser) scope.User = userId;
            }

            SystemLogWriter.Write(new SystemLogEntry
            {
                Type = SystemLogTypes.Request,
                Method = context.Request.Method,
                CostMs = stopwatch.ElapsedMilliseconds,
                Status = status,
                Result = outcome.Result,
                Message = outcome.Message,
                Parameters = SystemLogParameters.Build(RequestLogContext.GetParameters(context))
            });
        }
    }
}
