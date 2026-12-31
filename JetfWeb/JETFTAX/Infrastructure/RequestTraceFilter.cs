using JETFTAX.Extensions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using NLog;
using Service.Models.SystemLog;
using Service.Services.SystemLog;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace JETFTAX.Infrastructure
{
    /// <summary>
    /// 記錄每個 MVC action 的 request 開始與結束時間。
    /// </summary>
    public sealed class RequestTraceFilter : ActionFilterAttribute
    {
        private static readonly Logger Logger = LogManager.GetLogger("RequestTrace");
        private const string RequestTraceParamsKey = "RequestTraceFilter.Params";
        private const string RequestTraceStartTimeKey = "RequestTraceFilter.StartTimeUtc";

        /// <summary>
        /// Action 執行前紀錄 request begin。
        /// </summary>
        /// <param name="filterContext">目前 action context。</param>
        public override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            CacheRequestParameters(filterContext);
            CacheRequestStartTime(filterContext);
            LogRequest(filterContext, "Request_Begin");
            base.OnActionExecuting(filterContext);
        }

        /// <summary>
        /// Action 執行後紀錄 request end。
        /// </summary>
        /// <param name="filterContext">目前 action context。</param>
        public override void OnActionExecuted(ActionExecutedContext filterContext)
        {
            LogRequest(filterContext, "Request_End");
            var failure = RequestLogContext.FindFailure(filterContext.Result);
            if (failure != null) RequestLogContext.SetOutcome(filterContext.HttpContext, SystemLogResults.Failed, failure);
            base.OnActionExecuted(filterContext);
        }

        private static void LogRequest(FilterContext filterContext, string stage)
        {
            if (filterContext == null)
            {
                return;
            }

            MappedDiagnosticsLogicalContext.Set("userId", filterContext.HttpContext.GetLogUserId());

            var request = filterContext.HttpContext?.Request;
            if (request == null)
            {
                return;
            }

            var method = request.Method;
            var path = request.GetPath();
            if (stage == "Request_Begin")
            {
                var parameters = GetCachedParameters(filterContext);
                Logger.Debug($"{stage}[Debug] - [{method}] {path}{parameters}");
                return;
            }

            var costText = GetCostText(filterContext);
            Logger.Debug($"{stage}[Debug] - [{method}] {path}{costText}");
        }

        private static void CacheRequestParameters(ActionExecutingContext filterContext)
        {
            if (filterContext?.HttpContext == null)
            {
                return;
            }

            var parameters = SanitizeParameters(filterContext);
            RequestLogContext.SetParameters(filterContext.HttpContext, parameters);
            var method = filterContext.HttpContext.Request.Method;
            RunningOperations.Add(SystemLogWriter.Current, () => new SystemLogEntry
            {
                Type = SystemLogTypes.Request,
                Method = method,
                Parameters = SystemLogParameters.Build(parameters)
            });
            filterContext.HttpContext.Items[RequestTraceParamsKey] = BuildParameterText(parameters);
        }

        private static void CacheRequestStartTime(ActionExecutingContext filterContext)
        {
            if (filterContext?.HttpContext == null)
            {
                return;
            }

            filterContext.HttpContext.Items[RequestTraceStartTimeKey] = DateTime.UtcNow;
        }

        private static string GetCachedParameters(FilterContext filterContext)
        {
            var parameters = filterContext?.HttpContext?.Items[RequestTraceParamsKey] as string;
            return parameters ?? string.Empty;
        }

        private static string GetCostText(FilterContext filterContext)
        {
            if (filterContext?.HttpContext?.Items[RequestTraceStartTimeKey] is DateTime startTimeUtc)
            {
                var elapsed = DateTime.UtcNow - startTimeUtc;
                return $" | cost: {elapsed.TotalMilliseconds:0}ms";
            }

            return string.Empty;
        }

        /// <summary>整理要記錄的參數；密碼、金鑰、驗證碼、簽章與標示 LogMask 的內容改成 ***。</summary>
        private static Dictionary<string, object> SanitizeParameters(ActionExecutingContext filterContext)
        {
            var masked = (filterContext.ActionDescriptor?.Parameters ?? Array.Empty<ParameterDescriptor>()).OfType<ControllerParameterDescriptor>()
                .Where(parameter => parameter.ParameterInfo.IsDefined(typeof(LogMaskAttribute), false))
                .Select(parameter => parameter.Name)
                .ToList();
            return filterContext.ActionArguments
                .Where(parameter => parameter.Value != null)
                .ToDictionary(parameter => parameter.Key, parameter => masked.Contains(parameter.Key) || LogMasking.IsSecret(parameter.Key)
                    ? LogMasking.Secret
                    : SanitizeValue(parameter.Value, 0));
        }

        private static string BuildParameterText(Dictionary<string, object> payload)
        {
            if (payload.Count == 0)
            {
                return string.Empty;
            }

            try
            {
                return $" | Params={JetfJson.Serialize(payload)}";
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "RequestTraceFilter.BuildParameterText 發生錯誤");
                return $" | Params=<serialize failed: {ex.GetType().Name}: {ex.Message}>";
            }
        }

        private static object SanitizeValue(object value, int depth)
        {
            if (value == null)
            {
                return null;
            }

            if (depth >= 3)
            {
                return value.ToString();
            }

            var type = value.GetType();

            if (IsSimpleType(type))
            {
                return value;
            }

            if (value is IFormFile postedFile)
            {
                return new
                {
                    postedFile.FileName,
                    ContentLength = postedFile.Length,
                    postedFile.ContentType
                };
            }

            if (value is IEnumerable enumerable && !(value is string))
            {
                return enumerable.Cast<object>()
                    .Select(item => SanitizeValue(item, depth + 1))
                    .ToList();
            }

            return type
                .GetProperties(BindingFlags.Instance | BindingFlags.Public)
                .Where(property => property.CanRead && property.GetIndexParameters().Length == 0)
                .ToDictionary(
                    property => property.Name,
                    property =>
                    {
                        object propertyValue;
                        try
                        {
                            propertyValue = property.GetValue(value);
                        }
                        catch
                        {
                            propertyValue = null;
                        }

                        var isSecret = LogMasking.IsSecret(property.Name) || property.IsDefined(typeof(LogMaskAttribute), true);
                        return isSecret && !string.IsNullOrEmpty(propertyValue?.ToString()) ? LogMasking.Secret : SanitizeValue(propertyValue, depth + 1);
                    });
        }

        private static bool IsSimpleType(Type type)
        {
            var actualType = Nullable.GetUnderlyingType(type) ?? type;

            return actualType.IsPrimitive
                || actualType.IsEnum
                || actualType == typeof(string)
                || actualType == typeof(decimal)
                || actualType == typeof(DateTime)
                || actualType == typeof(DateTimeOffset)
                || actualType == typeof(TimeSpan)
                || actualType == typeof(Guid)
                || actualType == typeof(Uri)
                || actualType == typeof(byte[])
                || actualType == typeof(char)
                || actualType == typeof(bool)
                || actualType == typeof(short)
                || actualType == typeof(int)
                || actualType == typeof(long)
                || actualType == typeof(float)
                || actualType == typeof(double)
                || actualType == typeof(uint)
                || actualType == typeof(ulong)
                || actualType == typeof(ushort)
                || actualType == typeof(sbyte)
                || actualType == typeof(byte)
                || actualType == typeof(IntPtr)
                || actualType == typeof(UIntPtr)
                || typeof(IFormattable).IsAssignableFrom(actualType)
                || typeof(IConvertible).IsAssignableFrom(actualType);
        }
    }
}
