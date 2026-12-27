using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Service.Models;
using Service.Models.SystemLog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace JETFTAX.Infrastructure
{
    /// <summary>保存一次要求的參數與結果，由 RequestLogMiddleware 在要求結束時寫入系統紀錄。</summary>
    internal static class RequestLogContext
    {
        private const string ParametersKey = "RequestLog.Parameters";
        private const string OutcomeKey = "RequestLog.Outcome";

        /// <summary>保存已遮蔽密碼的參數。</summary>
        public static void SetParameters(HttpContext context, IDictionary<string, object> parameters) => context.Items[ParametersKey] = parameters;

        public static IDictionary<string, object> GetParameters(HttpContext context) => context.Items[ParametersKey] as IDictionary<string, object>;

        /// <summary>保存結果與說明。</summary>
        public static void SetOutcome(HttpContext context, string result, string message = null) => context.Items[OutcomeKey] = (result, message);

        /// <summary>沒有特別指定時，依 HTTP 狀態碼判斷。</summary>
        public static (string Result, string Message) GetOutcome(HttpContext context)
        {
            if (context.Items[OutcomeKey] is ValueTuple<string, string> outcome) return outcome;
            return context.Response.StatusCode >= StatusCodes.Status400BadRequest ? (SystemLogResults.Failed, null) : (SystemLogResults.Success, null);
        }

        /// <summary>
        /// 從 JSON 回應找出失敗訊息；不是 JSON 或成功時為 null。
        /// 現有功能用 status = "error"、success／IsSuccess = false 、error 有內容，或沒有檔案但有訊息（匯出）表示失敗。
        /// </summary>
        public static string FindFailure(IActionResult result)
        {
            if (!(result is JsonResult { Value: { } value }) || value is string || value is System.Collections.IEnumerable) return null;

            var properties = value.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public).Where(property => property.GetIndexParameters().Length == 0).ToList();
            object Get(string name) => properties.FirstOrDefault(property => string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))?.GetValue(value);

            var error = Get("error") as string;
            var failed = Get("status") is string status && !string.IsNullOrEmpty(status)
                ? status == Status.error
                : Get("success") is false || Get("isSuccess") is false || !string.IsNullOrWhiteSpace(error)
                    || (Get("fileGuid") is "" && !string.IsNullOrWhiteSpace(Get("msg") as string));
            if (!failed) return null;

            return new[] { Get("msg") as string, Get("message") as string, Get("errorMessage") as string, error }
                .FirstOrDefault(text => !string.IsNullOrWhiteSpace(text)) ?? string.Empty;
        }
    }
}
