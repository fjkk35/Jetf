using Microsoft.AspNetCore.Http;
using System;

namespace JETFTAX.Extensions
{
    public static class RequestExtensions
    {
        /// <summary>
        /// 沿用查詢紀錄的來源 IP 規則，取轉送清單第一筆，沒有轉送資訊時取連線位址。
        /// </summary>
        public static string GetClientIpAddress(this HttpRequest request)
        {
            var forwarded = request.Headers["X-Forwarded-For"].ToString();
            if (!string.IsNullOrEmpty(forwarded)) return forwarded.Split(',')[0];

            var address = request.HttpContext.Connection.RemoteIpAddress;
            return (address?.IsIPv4MappedToIPv6 == true ? address.MapToIPv4() : address)?.ToString();
        }

        /// <summary>jQuery 與 AngularJS 送出的 AJAX 要求。</summary>
        public static bool IsAjaxRequest(this HttpRequest request)
            => string.Equals(request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase);

        /// <summary>包含網站子目錄的路徑，供紀錄使用。</summary>
        public static string GetPath(this HttpRequest request) => request.PathBase.Add(request.Path).ToUriComponent();
    }
}
