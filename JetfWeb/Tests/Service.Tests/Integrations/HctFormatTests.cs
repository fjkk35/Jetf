using Service.Services.Job.SeaShenzhenHctTrackingJob;
using Service.Services.Job.SjlJob;
using Service.Services.Job.SjlJob.Domain;
using Service.Services.SeaShenzhenOriginal;
using Service.Services.SeaShenzhenOriginal.Domain;
using Service.Services.ShipmentInboundRecord;
using Service.Services.ShipmentInboundRecord.Domain;
using Service.Tests.Support;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using Xunit;

namespace Service.Tests.Integrations
{
    /// <summary>外部系統的要求與回應格式。只測格式轉換，不連線。</summary>
    public sealed class HctFormatTests
    {
        [Fact]
        public void 貨況要求內容列出每個單號()
        {
            Assert.Equal("<?xml version=\"1.0\" encoding=\"utf-8\"?><qrylist><order orderid=\"1\"></order><order orderid=\"A&amp;B\"></order></qrylist>",
                Private.Call<string>(typeof(HctTrackingQueryService), "BuildRequestXml", new[] { "1", "A&B" }.AsEnumerable()));
        }

        [Fact]
        public void 貨況回應依查詢順序回傳且查無資料時為空清單()
        {
            const string xml = "\uFEFF<r><orders ordersid=\"2\"><order wrktime=\"2026/01/02 08:30\" category=\"c\" status=\"已配達\" status_code=\"H01\"/><order wrktime=\"錯誤\" status_code=\"H02\"/></orders></r>";

            var results = Private.Call<List<HctTrackingResult>>(typeof(HctTrackingQueryService), "ParseResponseXml", xml, new[] { "1", "2" }.AsEnumerable());

            Assert.Equal(new[] { "1", "2" }, results.Select(result => result.TrackingNo));
            Assert.Empty(results[0].Statuses);
            Assert.Equal((new DateTime(2026, 1, 2, 8, 30, 0), "c", "已配達", "H01"),
                (results[1].Statuses[0].WorkTime, results[1].Statuses[0].Category, results[1].Statuses[0].Status, results[1].Statuses[0].StatusCode));
            Assert.Null(results[1].Statuses[1].WorkTime);
        }

        [Fact]
        public void 貨況查詢加密可還原且結果固定()
        {
            // 測試用金鑰，不是正式設定。
            const string key = "TESTKEY1", iv = "TESTIV12";
            var encrypted = Private.Call<string>(typeof(HctTrackingQueryService), "Encrypt", "中文 content", key, iv);

            Assert.Equal("中文 content", Private.Call<string>(typeof(HctTrackingQueryService), "Decrypt", encrypted, key, iv));
            Assert.Equal(encrypted, Private.Call<string>(typeof(HctTrackingQueryService), "Encrypt", "中文 content", key, iv));
            Assert.StartsWith("http://localhost/q?no=a%2Bb%3D&v=", Private.Call<string>(typeof(HctTrackingQueryService), "BuildUrl", "http://localhost/q", "a+b="));
        }

        [Theory]
        [InlineData("H01", true)]
        [InlineData("h17", true)]
        [InlineData("C99", true)]
        [InlineData("H13", false)]
        [InlineData("", false)]
        [InlineData(null, false)]
        public void 貨況代碼是否結案(string code, bool expected) =>
            Assert.Equal(expected, Private.Call<bool>(typeof(SeaShenzhenHctTrackingJobService), "IsClosed", code));

        [Fact]
        public void 託運要求包成SOAP並可由回應取出內容()
        {
            var envelope = XDocument.Parse(Private.Call<string>(typeof(SeaShenzhenHctClient), "BuildSoapEnvelope", "公司", "測試<密碼>", "[{\"a\":1}]"));
            Assert.Equal(new[] { "公司", "測試<密碼>", "[{\"a\":1}]" }, envelope.Descendants().Where(node => !node.HasElements).Select(node => node.Value));

            string Extract(string text) => Private.Call<string>(typeof(SeaShenzhenHctClient), "ExtractResponseJson", text);
            Assert.Equal("[1]", Extract("<a xmlns=\"x\"><TransData_JsonResult> [1] </TransData_JsonResult></a>"));
            Assert.Null(Extract("<a/>"));
            Assert.Null(Extract("不是 XML"));
            Assert.Null(Extract(null));
        }

        [Fact]
        public void 託運要求列出缺少的必要欄位()
        {
            string Validate(SeaShenzhenHctRequestItem item) => Private.Call<string>(typeof(SeaShenzhenHctClient), "ValidateRequestItem", item);

            Assert.Equal("必要欄位不足：epino、ercsig、ertel1、eraddr、eqamt、edelno", Validate(new SeaShenzhenHctRequestItem()));
            Assert.Null(Validate(new SeaShenzhenHctRequestItem { Epino = "1", Ercsig = "2", Ertel1 = "3", Eraddr = "4", Eqamt = "5", Edelno = "6" }));
        }

        /// <summary>saved 為寫入的代碼。0 的資料不會再傳送，因此失敗時不可為 0。</summary>
        [Theory]
        [InlineData("1", null, "失敗原因", false, "1", "失敗原因")]
        [InlineData("1", null, null, false, "1", "稅金 API 呼叫失敗")]
        [InlineData("0", " ", null, false, null, "稅金 API 未回傳業務結果")]
        [InlineData("0", "{\"code\":200,\"msg\":\"任意\"}", null, true, "0", "操作成功")]
        [InlineData("0", "{\"code\":500,\"msg\":\"業務失敗\"}", null, false, "500", "業務失敗")]
        [InlineData("0", "{\"code\":500}", null, false, "500", "{\"code\":500}")]
        [InlineData("0", "{\"code\":0,\"msg\":\"處理中\"}", null, false, null, "處理中")]
        [InlineData("0", "不是 JSON", null, true, "0", "操作成功")]
        public void 金祥富稅金回應的成功判斷(string code, string data, string message, bool success, string saved, string expected)
        {
            var result = (JhfTaxExecutionResultModel)Target.Call<SjlJobService>("BuildTaxExecutionResult", new JhfTaxResponseModel { Code = code, Data = data, Message = message });
            Assert.Equal((success, saved, expected), (result.IsSuccess, result.Code, result.Message));
        }

        /// <summary>白天異動的資料，當晚與後兩晚都在查詢範圍內。</summary>
        [Fact]
        public void 金祥富稅金沒有傳送成功時後兩晚補送()
        {
            var modified = new System.DateTime(2026, 12, 28, 15, 0, 0);
            bool IsIncluded(int day) => modified >= SjlJobService.GetModifyTimeStart(modified.Date.AddDays(day));

            Assert.Equal(new System.DateTime(2026, 12, 28, 22, 0, 0), SjlJobService.GetModifyTimeStart(new System.DateTime(2026, 12, 31, 22, 10, 0)));
            Assert.True(IsIncluded(0) && IsIncluded(1) && IsIncluded(2));
            Assert.False(IsIncluded(3));
        }

        [Theory]
        [InlineData("0", null, null, "Token API 未回傳 accessToken")]
        [InlineData("9", null, "驗證失敗", "驗證失敗")]
        [InlineData("9", null, " ", "Token API 呼叫失敗")]
        public void 捷利Token失敗訊息(string code, string data, string message, string expected)
        {
            var result = (JhfTaxExecutionResultModel)Target.Call<SjlJobService>("BuildTokenFailureResult", new JhfTaxResponseModel { Code = code, Data = data, Message = message });
            Assert.Equal((false, code, expected), (result.IsSuccess, result.Code, result.Message));
        }
    }
}
