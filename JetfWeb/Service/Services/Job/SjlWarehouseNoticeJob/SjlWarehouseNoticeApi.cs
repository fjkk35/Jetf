using Newtonsoft.Json;
using Service.EnumTax;
using Service.Services.Job.SjlWarehouseNoticeJob.Domain;
using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace Service.Services.Job.SjlWarehouseNoticeJob
{
    /// <summary>
    /// 呼叫捷利物流門戶的倉庫通知 API。
    /// </summary>
    public sealed class SjlWarehouseNoticeApi
    {
        /// <summary>捷利倉庫通知的網址，後面接各通知的路徑。</summary>
        private const string BaseUrl = "https://wl.sjlexpress.com/delivery/JFReceive/";

        /// <summary>等待捷利回應的時間上限。</summary>
        private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(30);

        private readonly IHttpClientFactory _httpClientFactory;
        private readonly SjlWarehouseNoticeOptions _options;

        /// <summary>
        /// 初始化捷利倉庫通知 API。
        /// </summary>
        /// <param name="httpClientFactory">HTTP 用戶端工廠。</param>
        /// <param name="options">包含 API 金鑰的設定。</param>
        public SjlWarehouseNoticeApi(IHttpClientFactory httpClientFactory, SjlWarehouseNoticeOptions options)
        {
            _httpClientFactory = httpClientFactory;
            _options = options;
        }

        /// <summary>
        /// 傳送一筆通知。
        /// </summary>
        /// <param name="noticeType">通知種類，決定呼叫的網址。</param>
        /// <param name="requestJson">傳送內容。</param>
        /// <returns>傳送結果。</returns>
        /// <exception cref="HttpRequestException">無法連線。</exception>
        /// <exception cref="TaskCanceledException">等待回應逾時。</exception>
        public async Task<SjlWarehouseNoticeSendResult> SendAsync(SjlWarehouseNoticeType noticeType, string requestJson)
        {
            using (var client = _httpClientFactory.CreateClient())
            using (var request = new HttpRequestMessage(HttpMethod.Post, GetUrl(noticeType)))
            {
                client.Timeout = RequestTimeout;
                request.Headers.Add("apikey", _options.ApiKey);
                request.Content = new StringContent(requestJson, Encoding.UTF8, "application/json");

                using (var response = await client.SendAsync(request))
                {
                    return ParseResponse(response.StatusCode, await response.Content.ReadAsStringAsync());
                }
            }
        }

        /// <summary>
        /// 取得通知種類對應的網址。
        /// </summary>
        /// <param name="noticeType">通知種類。</param>
        /// <returns>完整網址。</returns>
        /// <exception cref="ArgumentOutOfRangeException">不支援的通知種類。</exception>
        private static string GetUrl(SjlWarehouseNoticeType noticeType)
        {
            switch (noticeType)
            {
                case SjlWarehouseNoticeType.Inbound:
                    return $"{BaseUrl}inbound";
                case SjlWarehouseNoticeType.Outbound:
                    return $"{BaseUrl}outbound";
                case SjlWarehouseNoticeType.CancelOutbound:
                    return $"{BaseUrl}cancelOutbound";
                default:
                    throw new ArgumentOutOfRangeException(nameof(noticeType), noticeType, "不支援的通知種類");
            }
        }

        /// <summary>
        /// 依捷利文件判斷結果：HTTP 200 且 isSuccess 為 true 才算成功；
        /// 400 與 409 要修正資料才能再送；其他情況下次以相同內容重送。
        /// </summary>
        /// <param name="httpStatus">HTTP 狀態碼。</param>
        /// <param name="content">回應內容。</param>
        /// <returns>傳送結果。</returns>
        internal static SjlWarehouseNoticeSendResult ParseResponse(HttpStatusCode httpStatus, string content)
        {
            SjlWarehouseNoticeResponse response = null;
            try
            {
                response = JsonConvert.DeserializeObject<SjlWarehouseNoticeResponse>(content ?? string.Empty);
            }
            catch (JsonException)
            {
                // 閘道或系統錯誤時可能回傳 HTML，視為沒有業務結果，由下方以狀態碼判斷。
            }

            var status = SjlWarehouseNoticeStatus.Pending;
            if (httpStatus == HttpStatusCode.OK && response?.IsSuccess == true)
            {
                status = SjlWarehouseNoticeStatus.Success;
            }
            else if (httpStatus == HttpStatusCode.BadRequest || httpStatus == HttpStatusCode.Conflict)
            {
                status = SjlWarehouseNoticeStatus.Failed;
            }

            return new SjlWarehouseNoticeSendResult
            {
                Status = status,
                HttpStatus = (int)httpStatus,
                Message = string.IsNullOrWhiteSpace(response?.Message) ? "捷利沒有回傳說明" : response.Message
            };
        }
    }
}
