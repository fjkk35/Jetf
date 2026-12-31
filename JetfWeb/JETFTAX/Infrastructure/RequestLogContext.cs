using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Service.Models;
using Service.Models.SystemLog;
using System;
using System.Collections;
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
        private const int MaxReasons = 3;
        private const int MaxRowNumbers = 5;

        /// <summary>保存已遮蔽密碼的參數。</summary>
        public static void SetParameters(HttpContext context, IDictionary<string, object> parameters) => context.Items[ParametersKey] = parameters;

        public static IDictionary<string, object> GetParameters(HttpContext context) => context.Items[ParametersKey] as IDictionary<string, object>;

        /// <summary>保存結果與說明。</summary>
        public static void SetOutcome(HttpContext context, string result, string message = null) => context.Items[OutcomeKey] = (result, message);

        /// <summary>沒有特別指定時，依 HTTP 狀態碼與期間寫入的錯誤筆數判斷。</summary>
        public static (string Result, string Message) GetOutcome(HttpContext context, SystemLogScope scope)
        {
            if (context.Items[OutcomeKey] is ValueTuple<string, string> outcome)
                return (outcome.Item1, string.IsNullOrEmpty(outcome.Item2) ? scope.ErrorText : outcome.Item2);
            if (context.Response.StatusCode >= StatusCodes.Status400BadRequest) return (SystemLogResults.Failed, scope.ErrorText);
            return (scope.ErrorCount > 0 ? SystemLogResults.SuccessWithErrors : SystemLogResults.Success, scope.ErrorText);
        }

        /// <summary>使用者已離開頁面時的結果；離開前已經失敗（例如資料庫逾時）仍記為失敗，才不會漏掉。</summary>
        public static (string Result, string Message) GetAbortedOutcome(HttpContext context, SystemLogScope scope)
        {
            var (result, message) = GetOutcome(context, scope);
            return result == SystemLogResults.Failed
                ? (result, $"{message}（使用者已離開頁面）")
                : (SystemLogResults.Aborted, scope.ErrorText);
        }

        /// <summary>
        /// 從 JSON 回應找出失敗訊息；不是 JSON 或成功時為 null。
        /// 現有功能用 status = "error"、success／IsSuccess = false 、error 有內容，或沒有檔案但有訊息（匯出）表示失敗。
        /// 上傳檢查未通過時，加上主要原因與列號。
        /// </summary>
        public static string FindFailure(IActionResult result)
        {
            if (!(result is JsonResult { Value: { } value }) || value is string || value is IEnumerable) return null;

            object Get(string name) => GetValue(value, name);

            var error = Get("error") as string;
            var failed = Get("status") is string status && !string.IsNullOrEmpty(status)
                ? status == Status.error
                : Get("success") is false || Get("isSuccess") is false || !string.IsNullOrWhiteSpace(error)
                    || (Get("fileGuid") is "" && !string.IsNullOrWhiteSpace(Get("msg") as string));
            if (!failed) return null;

            var message = new[] { Get("msg") as string, Get("message") as string, Get("errorMessage") as string, error }
                .FirstOrDefault(text => !string.IsNullOrWhiteSpace(text)) ?? string.Empty;
            return $"{message}{DescribeReasons(Get("ReturnObject"))}";
        }

        /// <summary>彙總上傳失敗的原因，例如「　原因：單號：查無資料，2 筆（第 3、5 列）」；沒有逐列原因時為 null。</summary>
        private static string DescribeReasons(object returnObject)
        {
            // 只看已經在記憶體中的清單，不可觸發查詢。
            var rows = returnObject as ICollection ?? GetValue(returnObject, "Errors") as ICollection ?? GetValue(returnObject, "Data") as ICollection;
            if (rows == null) return null;

            var reasons = rows.Cast<object>()
                .Select(row => (Reason: FindReason(row), RowNo: GetValue(row, "RowNo") as int?))
                .Where(row => !string.IsNullOrWhiteSpace(row.Reason))
                .GroupBy(row => row.Reason)
                .OrderByDescending(group => group.Count())
                .ToList();
            if (reasons.Count == 0) return null;

            var texts = reasons.Take(MaxReasons).Select(group =>
            {
                var numbers = group.Where(row => row.RowNo > 0).Select(row => row.RowNo).Distinct().ToList();
                var location = numbers.Count == 0 ? null : $"（第 {string.Join("、", numbers.Take(MaxRowNumbers))} 列{(numbers.Count > MaxRowNumbers ? "…" : null)}）";
                return $"{group.Key}，{group.Count()} 筆{location}";
            });
            return $"　原因：{string.Join("；", texts)}{(reasons.Count > MaxReasons ? $"；另有 {reasons.Count - MaxReasons} 種原因" : null)}";
        }

        private static string FindReason(object row)
        {
            if (row is string text) return text;

            var reason = GetValue(row, "FailReason") as string ?? GetValue(row, "Reason") as string;
            return GetValue(row, "FieldName") is string field && !string.IsNullOrWhiteSpace(field) && !string.IsNullOrWhiteSpace(reason) ? $"{field}：{reason}" : reason;
        }

        private static object GetValue(object source, string name)
            => source?.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public)
                .FirstOrDefault(property => property.GetIndexParameters().Length == 0 && string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))?.GetValue(source);
    }
}
