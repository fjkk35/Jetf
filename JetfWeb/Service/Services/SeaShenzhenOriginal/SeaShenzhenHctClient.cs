using Newtonsoft.Json;
using NLog;
using Service.Data;
using Service.Services.SeaShenzhenOriginal.Domain;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace Service.Services.SeaShenzhenOriginal
{
    /// <summary>
    /// 人工調整與排程共用的新竹物流 EDI 傳送及回應解析。
    /// </summary>
    public sealed class SeaShenzhenHctClient : IDisposable
    {
        private const string DefaultApiUrl = "https://hctrt.hct.com.tw/edi_webservice2/service1.asmx";
        private const string DefaultSoapAction = "http://tempuri.org/TransData_Json";
        private const string DefaultCompany = "04974971408";
        private const string DefaultPassword = "24951752";
        private const string DefaultCustomerCode = "04742171291";
        private static readonly XNamespace SoapNamespace = "http://schemas.xmlsoap.org/soap/envelope/";
        private static readonly XNamespace ServiceNamespace = "http://tempuri.org/";
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();
        private readonly HttpClient _client;

        /// <summary>
        /// 使用預設 HTTP 處理常式建立新竹物流用戶端。
        /// </summary>
        public SeaShenzhenHctClient() : this(new HttpClientHandler())
        {
        }

        /// <summary>
        /// 使用指定的 HTTP 處理常式建立用戶端，單次請求逾時設為 60 秒。
        /// </summary>
        /// <param name="handler">負責實際傳送請求或在測試時模擬物流回應的處理常式。</param>
        public SeaShenzhenHctClient(HttpMessageHandler handler)
        {
            _client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(60) };
        }

        /// <summary>
        /// 釋放 HTTP 用戶端及其持有的處理常式。
        /// </summary>
        public void Dispose()
        {
            _client.Dispose();
        }

        /// <summary>
        /// 以指定到付款建立傳送紀錄，保留原始託運資料不變，且不記錄 SOAP 帳密。
        /// </summary>
        /// <param name="original">提供報關、收件及配送資訊的託運原檔。</param>
        /// <param name="cc">本次要傳送的到付款，人工調整時使用新金額，排程使用原檔金額。</param>
        /// <returns>包含請求 JSON 及驗證結果的紀錄，由呼叫端負責寫入資料庫。</returns>
        internal static SeaShenzhenHctSendLogEntity CreateLog(SeaShenzhenOriginalEntity original, double? cc)
        {
            var item = BuildRequestItem(original, cc);
            var validationMessage = ValidateRequestItem(item);
            return new SeaShenzhenHctSendLogEntity
            {
                SeaShenzhenOriginalId = original.Id,
                JetfSerial = original.JetfSerial,
                RequestJson = JsonConvert.SerializeObject(new[] { item }),
                CreatedTime = DateTime.Now,
                // 人工調整會預先寫入請求，P 代表尚無確定的傳送結果。
                Success = validationMessage == null ? "P" : "N",
                ErrMsg = validationMessage
            };
        }

        /// <summary>
        /// 傳送單筆託運資料，將 HTTP、業務錯誤及逾時一併記入此次紀錄。
        /// </summary>
        /// <param name="log">待傳送的紀錄。若已含驗證錯誤則略過傳送，否則將回應及結果寫回此物件。</param>
        internal async Task SendAsync(SeaShenzhenHctSendLogEntity log)
        {
            if (log.ErrMsg != null)
            {
                return;
            }

            log.Success = "N";
            try
            {
                var envelope = BuildSoapEnvelope(DefaultCompany, DefaultPassword, log.RequestJson);
                using (var request = new HttpRequestMessage(HttpMethod.Post, DefaultApiUrl))
                {
                    request.Content = new StringContent(envelope, Encoding.UTF8, "text/xml");
                    request.Headers.Add("SOAPAction", "\"" + DefaultSoapAction + "\"");

                    using (var response = await _client.SendAsync(request))
                    {
                        var raw = response.Content == null ? null : await response.Content.ReadAsStringAsync();
                        var json = ExtractResponseJson(raw);
                        log.ResponseJson = json ?? raw;

                        if (!response.IsSuccessStatusCode)
                        {
                            log.ErrMsg = $"HCT API HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                            return;
                        }

                        if (string.IsNullOrWhiteSpace(json))
                        {
                            log.ErrMsg = "HCT API 回傳內容無法解析";
                            return;
                        }

                        var items = JsonConvert.DeserializeObject<List<SeaShenzhenHctResponseItem>>(json);
                        if (items == null || items.Count != 1 || items[0] == null)
                        {
                            log.ErrMsg = "HCT API 未回傳單筆託運結果";
                            return;
                        }

                        var code = items[0].Success?.Trim().ToUpperInvariant();
                        log.Success = code?.Length == 1 ? code : "N";
                        log.ErrMsg = NormalizeText(items[0].ErrMsg);
                        if (!IsSuccess(log.Success) && log.ErrMsg == null)
                        {
                            log.ErrMsg = "HCT API 回傳失敗";
                        }
                    }
                }
            }
            catch (OperationCanceledException ex)
            {
                Logger.Error(ex, "傳送單筆託運資料時發生錯誤");
                log.ErrMsg = "新竹物流傳送逾時，請先確認物流端是否已收到資料";
            }
            catch (HttpRequestException ex)
            {
                Logger.Error(ex, "傳送單筆託運資料時發生錯誤");
                log.ErrMsg = "新竹物流連線失敗：" + ex.Message;
            }
            catch (JsonException ex)
            {
                Logger.Error(ex, "傳送單筆託運資料時發生錯誤");
                log.ErrMsg = "HCT API 回應 JSON 解析失敗：" + ex.Message;
            }
            catch (Exception ex)
            {
                Logger.Error(ex, $"新竹物流傳送異常，託運資料編號 {log.SeaShenzhenOriginalId}");
                log.ErrMsg = "新竹物流傳送異常，請先確認物流端是否已收到資料";
            }
            finally
            {
                // ErrMsg 欄位上限為 100，完整回應另存 ResponseJson。
                if (log.ErrMsg?.Length > 100)
                {
                    log.ErrMsg = log.ErrMsg.Substring(0, 100);
                }
            }
        }

        /// <summary>
        /// 依新竹物流回傳的業務代碼判斷是否成功，人工調整、排程與紀錄查詢共用此規則。
        /// </summary>
        /// <param name="code">新竹物流回應中的 success 欄位。</param>
        /// <returns>代碼為 Y 或 R 時回傳 true，不區分大小寫。</returns>
        internal static bool IsSuccess(string code)
        {
            return string.Equals(code, "Y", StringComparison.OrdinalIgnoreCase)
                || string.Equals(code, "R", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// 將託運原檔轉為新竹物流要求的單筆資料，重量與金額使用固定的小數點格式。
        /// </summary>
        /// <param name="original">提供本次配送資訊的託運原檔。</param>
        /// <param name="cc">要填入 eqmny 的到付款，未提供時以 0 傳送。</param>
        private static SeaShenzhenHctRequestItem BuildRequestItem(SeaShenzhenOriginalEntity original, double? cc)
        {
            return new SeaShenzhenHctRequestItem
            {
                Epino = original.TrackingNo,
                Ercsig = original.Importer,
                Ertel1 = original.ImporterPhone,
                Eraddr = original.ImporterAddress,
                Ejamt = "1",
                Eqamt = original.DlvGw.ToString("0.###", CultureInfo.InvariantCulture),
                Escsno = DefaultCustomerCode,
                Edelno = original.JetfSerial,
                Eqmny = cc.HasValue
                    ? cc.Value.ToString("0.##", CultureInfo.InvariantCulture)
                    : "0"
            };
        }

        /// <summary>
        /// 傳送前檢查新竹物流要求的報關號碼、收件資訊、重量及託運單號。
        /// </summary>
        /// <returns>缺少必要欄位時回傳包含欄位名稱的錯誤訊息，驗證通過時回傳 null。</returns>
        private static string ValidateRequestItem(SeaShenzhenHctRequestItem item)
        {
            var missingFields = new List<string>();

            if (string.IsNullOrWhiteSpace(item.Epino))
            {
                missingFields.Add("epino");
            }

            if (string.IsNullOrWhiteSpace(item.Ercsig))
            {
                missingFields.Add("ercsig");
            }

            if (string.IsNullOrWhiteSpace(item.Ertel1))
            {
                missingFields.Add("ertel1");
            }

            if (string.IsNullOrWhiteSpace(item.Eraddr))
            {
                missingFields.Add("eraddr");
            }

            if (string.IsNullOrWhiteSpace(item.Eqamt))
            {
                missingFields.Add("eqamt");
            }

            if (string.IsNullOrWhiteSpace(item.Edelno))
            {
                missingFields.Add("edelno");
            }

            return missingFields.Count == 0
                ? null
                : "必要欄位不足：" + string.Join("、", missingFields);
        }

        /// <summary>
        /// 從 SOAP 回應的 TransData_JsonResult 節點取出 JSON 文字。
        /// </summary>
        /// <returns>節點內容。若 XML 無法解析、缺少節點或內容為空白，則回傳 null。</returns>
        private static string ExtractResponseJson(string rawResponse)
        {
            if (string.IsNullOrWhiteSpace(rawResponse))
            {
                return null;
            }

            try
            {
                var document = XDocument.Parse(rawResponse);
                var resultNode = document.Descendants()
                    .FirstOrDefault(x => x.Name.LocalName == "TransData_JsonResult");

                return resultNode == null
                    ? null
                    : NormalizeText(resultNode.Value);
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// 將驗證資料與託運 JSON 組成 TransData_Json 的 SOAP 請求。
        /// </summary>
        /// <param name="company">新竹物流提供的公司代號。</param>
        /// <param name="password">呼叫物流服務所需的密碼。</param>
        /// <param name="requestJson">包含單筆託運資料的 JSON 陣列。</param>
        /// <returns>含帳密的 SOAP 請求本文，僅供傳送使用，不可寫入傳送紀錄。</returns>
        private static string BuildSoapEnvelope(string company, string password, string requestJson)
        {
            var document = new XDocument(
                new XDeclaration("1.0", "utf-8", null),
                new XElement(SoapNamespace + "Envelope",
                    new XAttribute(XNamespace.Xmlns + "xsi", "http://www.w3.org/2001/XMLSchema-instance"),
                    new XAttribute(XNamespace.Xmlns + "xsd", "http://www.w3.org/2001/XMLSchema"),
                    new XElement(SoapNamespace + "Body",
                        new XElement(ServiceNamespace + "TransData_Json",
                            new XElement(ServiceNamespace + "company", company),
                            new XElement(ServiceNamespace + "password", password),
                            new XElement(ServiceNamespace + "json", requestJson)))));

            var declaration = document.Declaration == null
                ? string.Empty
                : document.Declaration + Environment.NewLine;

            return declaration + document.ToString(SaveOptions.DisableFormatting);
        }

        /// <summary>
        /// 去除回應文字前後的空白，將空字串及純空白統一轉為 null。
        /// </summary>
        private static string NormalizeText(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }
}
