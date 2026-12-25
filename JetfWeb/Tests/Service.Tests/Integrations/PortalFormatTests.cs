using Newtonsoft.Json.Linq;
using Service.Models.AiAssistant;
using Service.Services.AiAssistant;
using Service.Services.CptTradeVan;
using Service.Services.Ezway;
using Service.Services.LineLogin;
using Service.Services.ScanCargoCustomer;
using Service.Tests.Support;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using Xunit;

namespace Service.Tests.Integrations
{
    /// <summary>EZWay、關貿、LINE 的欄位轉換與紀錄遮罩。只測格式轉換，不連線。</summary>
    public sealed class PortalFormatTests
    {
        [Theory]
        [InlineData("token", "abcdef", "***(6)")]
        [InlineData("USERPWD", "abcdef", "***(6)")]
        [InlineData("captcha", "1234", "***(4)")]
        [InlineData("idNo", "A100000000", "A1******00")]
        [InlineData("telNo", "123", "***")]
        [InlineData("hawbNo", "T1", "T1")]
        public void EZWay紀錄遮蔽機密與個資(string field, string value, string expected)
        {
            var source = new JObject { ["items"] = new JArray(new JObject { [field] = value }) };
            var result = Private.Call<JToken>(typeof(EzwayApiService), "SanitizeLogToken", source, null);
            Assert.Equal(expected, (string)result["items"][0][field]);
        }

        [Fact]
        public void EZWay紀錄只保留前五筆並截斷過長文字()
        {
            JToken Sanitize(JToken token) => Private.Call<JToken>(typeof(EzwayApiService), "SanitizeLogToken", token, null);

            var list = Sanitize(new JArray(Enumerable.Range(1, 6)));
            Assert.Equal((6, 5), ((int)list["count"], list["preview"].Count()));
            Assert.Equal(5, Sanitize(new JArray(Enumerable.Range(1, 5))).Count());

            var text = new string('x', 241);
            Assert.Equal("<omitted length=241>", (string)Sanitize(new JObject { ["data"] = text })["data"]);
            Assert.Equal($"{text.Substring(1)}...", (string)Sanitize(new JObject { ["memo"] = text })["memo"]);
        }

        [Theory]
        [InlineData("20260102", "030405", "2026/01/02 03:04:05")]
        [InlineData("20260102", "0304", "2026/01/02 03:04:00")]
        [InlineData("2026-01-02T03:04:05", null, "2026/01/02 03:04:05")]
        [InlineData(" 2026/01/02 ", null, "2026/01/02 00:00:00")]
        [InlineData("2026-01-02 03:04", "0909", "2026/01/02 03:04:00")]
        [InlineData("無法辨識", "x", "無法辨識 x")]
        [InlineData(null, " ", "")]
        public void EZWay回覆時間統一格式(string date, string time, string expected) =>
            Assert.Equal(expected, Private.Call<string>(typeof(EzwayApiService), "FormatApiDateTime", date, time));

        [Fact]
        public void EZWay查詢單號去除空白與重複並檢查長度()
        {
            List<string> Validate(string text) => Private.Call<List<string>>(typeof(EzwayApiService), "ValidateQueryRequest", Sample.Of<global::Service.Services.Ezway.Domain.EzwayQueryRequest>(1, request => request.HawbNo = text));

            Assert.Equal(new[] { "A1", "B2" }, Validate(" A1 \r\n\r\na1\nB2"));
            Assert.Equal("請輸入分提單號", Assert.Throws<InvalidOperationException>(() => Validate(" \n ")).Message);
            Assert.Equal("分提單號碼最長 35 碼", Assert.Throws<InvalidOperationException>(() => Validate(new string('1', 36))).Message);
            Assert.Single(Validate(new string('1', 35)));
        }

        [Theory]
        [InlineData("Bearer  abc ", "abc")]
        [InlineData("bearer abc", "abc")]
        [InlineData(" abc ", "abc")]
        [InlineData(" ", null)]
        public void 移除權杖前綴(string value, string expected) =>
            Assert.Equal(expected, Private.Call<string>(typeof(EzwayApiService), "NormalizeBearerToken", value));

        [Theory]
        [InlineData("abc", "900150983cd24fb0d6963f7d28e17f72")]
        [InlineData("", "d41d8cd98f00b204e9800998ecf8427e")]
        public void 簽章使用小寫MD5(string value, string expected) =>
            Assert.Equal(expected, Private.Call<string>(typeof(EzwayApiService), "ComputeMd5LowerHex", value));

        [Theory]
        [InlineData("ok", null, true)]
        [InlineData("success", "成功", true)]
        [InlineData("fail", "成功", false)]
        [InlineData("ok", "部分失敗", false)]
        [InlineData("fail", "查無資料", true)]
        [InlineData(null, "傳送成功", true)]
        [InlineData(null, null, false)]
        public void 關貿回應的成功判斷(string status, string message, bool expected) =>
            Assert.Equal(expected, Private.Call<bool>(typeof(CptPortalApi), "IsSuccessfulResponse", status, message));

        [Fact]
        public void LINE身分權杖取得電子郵件()
        {
            string Part(string json) => Convert.ToBase64String(Encoding.UTF8.GetBytes(json)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
            object Read(string token) => Target.Call<LineLoginService>("GetEmailFromIdToken", token);

            Assert.Equal("test@example.com", Read($"{Part("{\"alg\":\"none\"}")}.{Part("{\"email\":\"test@example.com\"}")}."));
            Assert.Null(Read($"{Part("{\"alg\":\"none\"}")}.{Part("{\"sub\":\"1\"}")}."));
            Assert.Equal(string.Empty, Read("不是權杖"));
        }

        [Fact]
        public void 掃貨明細排除空快回艙資料()
        {
            var service = Target.Create(typeof(ScanCargoCustomerService));
            DataTable Exclude(params string[] excluded) => (DataTable)Target.Call(service, "GetScanCargoCustomerDetailsExclude",
                Tables.Create("Data", new object[] { "A" }, new object[] { "B" }), Tables.Create("Data", excluded.Select(value => new object[] { value }).ToArray()));

            Assert.Equal("B", Assert.Single(Exclude("A").Rows.Cast<DataRow>())["Data"]);
            Assert.Equal(2, Exclude().Rows.Count);
            // 目前全部排除時會拋出例外，畫面會顯示錯誤而不是空清單。
            Assert.Throws<InvalidOperationException>(() => Exclude("A", "B"));
        }

        [Fact]
        public void AI提示列出可讀文件沒有權限的功能與日期()
        {
            string Build(IReadOnlyList<AiKnowledgeDocument> documents, params string[] denied) =>
                AiAssistantPrompt.Build(new AiKnowledgeAccess(documents, denied, null), new DateTime(2026, 1, 2)).Replace("\r\n", "\n");

            var document = Sample.Of<AiKnowledgeDocument>(1);
            var text = Build(new[] { document }, "功能甲", "功能乙");
            Assert.Contains($"- {document.Name}：{document.Summary}（其中沒有權限的功能：", text);
            Assert.EndsWith("## 沒有權限的功能\n\n功能甲、功能乙\n\n今天日期：2026-01-02", text);
            Assert.DoesNotContain(document.Content, text);

            var empty = Build(new AiKnowledgeDocument[0]);
            Assert.Contains("（此帳號沒有可以讀的知識文件）", empty);
            Assert.EndsWith("（無）\n\n今天日期：2026-01-02", empty);
        }
    }
}
