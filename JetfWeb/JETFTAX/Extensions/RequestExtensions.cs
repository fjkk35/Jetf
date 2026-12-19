using System.Web;

namespace JETFTAX.Extensions
{
    public static class RequestExtensions
    {
        /// <summary>
        /// 沿用查詢紀錄的來源 IP 規則，取轉送清單第一筆，沒有轉送資訊時取連線位址。
        /// </summary>
        public static string GetClientIpAddress(this HttpRequestBase request)
        {
            var variables = request?.ServerVariables;
            var forwarded = variables?["HTTP_X_FORWARDED_FOR"];
            return string.IsNullOrEmpty(forwarded) ? variables?["REMOTE_ADDR"] : forwarded.Split(',')[0];
        }
    }
}
