using Service.Services.ShipmentInboundRecord.Domain;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;

namespace Service.Services.ShipmentInboundRecord
{
    /// <summary>
    /// HCT 貨況查詢服務，提供單筆查詢網址及多筆貨況查詢。
    /// </summary>
    public sealed class HctTrackingQueryService
    {
        private const string QueryUrl = "https://hctapiweb.hct.com.tw/phone/searchGoods_Main.aspx";
        private const string XmlQueryUrl = "https://hctapiweb.hct.com.tw/phone/searchGoods_Main_Xml.ashx";

        /// <summary>
        /// 多筆查詢每次送出的貨號數，HCT 規定單次上限為 100 筆。
        /// </summary>
        public const int QueryBatchSize = 10;

        // 請以 HCT 正式文件值取代下列三個佔位值，不要填入測試範例參數。
        private const string QueryIv = "PWNKUJHR";
        private const string QueryValue = "6EFA0898993F4CF9CC1E0CE73D7A241B";
        private const int QueryKeyOffsetDays = 56;

        private readonly IHttpClientFactory _httpClientFactory;

        /// <summary>
        /// 初始化使用 HTTP 用戶端工廠的貨況查詢服務。
        /// </summary>
        /// <param name="httpClientFactory">HTTP 用戶端工廠。</param>
        public HctTrackingQueryService(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
        }

        /// <summary>
        /// 建立 HCT 貨號查詢網址。
        /// </summary>
        /// <param name="trackingNo">貨號。</param>
        /// <returns>包含加密貨號與 v 參數的 HCT 查詢網址。</returns>
        public string BuildQueryUrl(string trackingNo)
        {
            if (string.IsNullOrWhiteSpace(trackingNo))
            {
                throw new ArgumentException("貨號不可為空白。", nameof(trackingNo));
            }

            return BuildUrl(QueryUrl, Encrypt(trackingNo.Trim(), GetQueryKey(), QueryIv));
        }

        /// <summary>
        /// 以 XML 模式查詢多筆貨號的貨況，超過 <see cref="QueryBatchSize"/> 筆時自動分批依序查詢。
        /// </summary>
        /// <param name="trackingNos">貨號清單，空白及重複的貨號會略過。</param>
        /// <returns>每個貨號各一筆結果，查無貨況的貨號其貨況清單為空。</returns>
        /// <exception cref="InvalidOperationException">HCT 連線失敗、逾時或回傳內容無法解析。</exception>
        public async Task<List<HctTrackingResult>> QueryAsync(IEnumerable<string> trackingNos)
        {
            if (trackingNos == null)
            {
                throw new ArgumentNullException(nameof(trackingNos));
            }

            var distinctTrackingNos = trackingNos
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim())
                .Distinct()
                .ToList();

            var results = new List<HctTrackingResult>();
            using (var client = _httpClientFactory.CreateClient(nameof(HctTrackingQueryService)))
            {
                client.Timeout = TimeSpan.FromSeconds(60);

                // HCT 要求等待前次結果回傳後才可再次提交，因此各批次不可同時送出。
                for (var i = 0; i < distinctTrackingNos.Count; i += QueryBatchSize)
                {
                    var batch = distinctTrackingNos.Skip(i).Take(QueryBatchSize).ToList();
                    results.AddRange(await QueryBatchAsync(client, batch));
                }
            }

            return results;
        }

        private static async Task<List<HctTrackingResult>> QueryBatchAsync(HttpClient client, List<string> trackingNos)
        {
            // 加密與解密使用同一把金鑰，避免查詢期間跨日造成金鑰不同。
            var key = GetQueryKey();
            var url = BuildUrl(XmlQueryUrl, Encrypt(BuildRequestXml(trackingNos), key, QueryIv));

            string content;
            try
            {
                using (var response = await client.PostAsync(url, new StringContent(string.Empty)))
                {
                    if (!response.IsSuccessStatusCode)
                    {
                        throw new InvalidOperationException(
                            $"HCT 貨況查詢失敗：HTTP {(int)response.StatusCode} {response.ReasonPhrase}");
                    }

                    content = await response.Content.ReadAsStringAsync();
                }
            }
            catch (OperationCanceledException ex)
            {
                throw new InvalidOperationException("HCT 貨況查詢逾時。", ex);
            }
            catch (HttpRequestException ex)
            {
                throw new InvalidOperationException($"HCT 貨況查詢連線失敗：{ex.Message}", ex);
            }

            try
            {
                return ParseResponseXml(Decrypt(content.Trim(), key, QueryIv), trackingNos);
            }
            catch (Exception ex) when (ex is FormatException || ex is CryptographicException || ex is XmlException)
            {
                throw new InvalidOperationException("HCT 貨況查詢回傳內容無法解析。", ex);
            }
        }

        private static string BuildRequestXml(IEnumerable<string> trackingNos)
        {
            // 加入空字串內容，輸出 HCT 文件範例使用的 <order></order> 格式。
            var root = new XElement("qrylist",
                trackingNos.Select(x => new XElement("order", new XAttribute("orderid", x), string.Empty)));

            return $"<?xml version=\"1.0\" encoding=\"utf-8\"?>{root.ToString(SaveOptions.DisableFormatting)}";
        }

        private static List<HctTrackingResult> ParseResponseXml(string xml, IEnumerable<string> trackingNos)
        {
            var statuses = XDocument.Parse(xml.Trim('\uFEFF'))
                .Descendants("orders")
                .ToLookup(x => (string)x.Attribute("ordersid"), x => x.Elements("order"));

            return trackingNos
                .Select(trackingNo => new HctTrackingResult
                {
                    TrackingNo = trackingNo,
                    Statuses = statuses[trackingNo]
                        .SelectMany(x => x)
                        .Select(x => new HctTrackingStatus
                        {
                            WorkTime = ParseWorkTime((string)x.Attribute("wrktime")),
                            Category = (string)x.Attribute("category"),
                            Status = (string)x.Attribute("status"),
                            StatusCode = (string)x.Attribute("status_code")
                        })
                        .ToList()
                })
                .ToList();
        }

        private static DateTime? ParseWorkTime(string value)
        {
            return DateTime.TryParseExact(
                value,
                "yyyy/MM/dd HH:mm",
                CultureInfo.InvariantCulture,
                DateTimeStyles.AllowWhiteSpaces,
                out var workTime)
                ? workTime
                : (DateTime?)null;
        }

        private static string GetQueryKey()
        {
            return DateTime.Today
                .AddDays(QueryKeyOffsetDays)
                .ToString("yyyyMMdd", CultureInfo.InvariantCulture);
        }

        private static string BuildUrl(string url, string encryptedContent)
        {
            return $"{url}?no={Uri.EscapeDataString(encryptedContent)}&v={Uri.EscapeDataString(QueryValue)}";
        }

        private static string Encrypt(string content, string key, string iv)
        {
            var bytes = Encoding.UTF8.GetBytes(content);
            using (var des = new DESCryptoServiceProvider())
            using (var encryptor = des.CreateEncryptor(Encoding.UTF8.GetBytes(key), Encoding.UTF8.GetBytes(iv)))
            {
                return Convert.ToBase64String(encryptor.TransformFinalBlock(bytes, 0, bytes.Length));
            }
        }

        private static string Decrypt(string content, string key, string iv)
        {
            var bytes = Convert.FromBase64String(content);
            using (var des = new DESCryptoServiceProvider())
            using (var decryptor = des.CreateDecryptor(Encoding.UTF8.GetBytes(key), Encoding.UTF8.GetBytes(iv)))
            {
                return Encoding.UTF8.GetString(decryptor.TransformFinalBlock(bytes, 0, bytes.Length));
            }
        }
    }
}
