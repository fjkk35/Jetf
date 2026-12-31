using NLog;
using Service.Models.SystemLog;
using Service.Services.SystemLog;
using Service.Tests.Support;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace Service.Tests.SystemLog
{
    /// <summary>系統紀錄的遮蔽、格式與查詢。</summary>
    public sealed class SystemLogTests
    {
        [Theory]
        [InlineData("password", true)]
        [InlineData("Password", true)]
        [InlineData("NewPassword", true)]
        [InlineData("AcctPw", true)]
        [InlineData("UserPd", true)]
        [InlineData("sign", true)]
        [InlineData("CaptchaCode", true)]
        [InlineData("AccountSessionKey", true)]
        [InlineData("Token", true)]
        [InlineData("SignOutDateStart", false)]
        [InlineData("SignInTime", false)]
        [InlineData("CustCode", false)]
        [InlineData("code", false)]
        [InlineData(null, false)]
        public void 依名稱判斷是否為密碼或簽章(string name, bool expected) => Assert.Equal(expected, LogMasking.IsSecret(name));

        [Theory]
        [InlineData("Data Source=db;User ID=sa;Password=p@ss w;Timeout=5", "Data Source=db;User ID=***;Password=*** w;Timeout=5")]
        [InlineData("Authorization: Bearer abc.def-1", "Authorization: Bearer ***")]
        [InlineData("https://api.telegram.org/bot123:AbC-d_e/sendMessage", "https://api.telegram.org/bot***/sendMessage")]
        [InlineData("證號 A100000000 電話 0900-000-000、(02)0000-0000", "證號 [個資] 電話 [個資]、[個資]")]
        [InlineData("String or binary data would be truncated in table 't', column 'c'. Truncated value: '測試地址'.", "String or binary data would be truncated in table 't', column 'c'. Truncated value: [個資].")]
        [InlineData("單號 109000000001 不存在", "單號 109000000001 不存在")]
        [InlineData(" ", null)]
        public void 遮蔽訊息內的密碼與個資(string text, string expected) => Assert.Equal(expected, LogMasking.MaskText(text, 500));

        [Fact]
        public void 過長的訊息會截斷() => Assert.Equal("12345…", LogMasking.MaskText("1234567890", 5));

        [Fact]
        public void 個資參數不提供給AI()
        {
            var parameters = SystemLogParameters.Build(new Dictionary<string, object>
            {
                ["request"] = new Dictionary<string, object>
                {
                    ["StartDate"] = new DateTime(2026, 12, 1), ["CustCode"] = "CN00102", ["Recipient"] = "測試姓名", ["Remark"] = "測試備註", ["Empty"] = null,
                    ["IsSend"] = true, ["Page"] = 2, ["Tel"] = 27000000L, ["Password"] = "***"
                },
                ["TrackingNoList"] = Enumerable.Range(1, 7).Select(number => (object)$"T{number}").ToList()
            });

            Assert.Equal("StartDate=2026-12-01; CustCode=CN00102; Recipient=（有填寫，內容不提供）; Remark=測試備註; IsSend=true; Page=2; Tel=（有填寫，內容不提供）; Password=***; TrackingNoList筆數=7; TrackingNoList=T1; TrackingNoList=T2; TrackingNoList=T3; TrackingNoList=T4; TrackingNoList=T5",
                SystemLogParameters.DescribeForAi(parameters, "/Test/Index", out var hidden));
            Assert.True(hidden);
            Assert.Contains("Recipient=測試姓名", SystemLogParameters.Describe(parameters, "/Test/Index"));
            Assert.Equal(string.Empty, SystemLogParameters.DescribeForAi(null, null, out hidden));
            Assert.False(hidden);
        }

        /// <summary>同一個參數，依查詢類型或修改的欄位決定是不是個資。</summary>
        [Theory]
        [InlineData("SearchType", "phone", "SearchValue", true)]
        [InlineData("SearchType", "trackingNo", "SearchValue", false)]
        [InlineData("Other", "trackingNo", "SearchValue", true)]
        [InlineData("field", "Importer", "newValue", true)]
        [InlineData("field", "Importer_Id", "newValue", true)]
        [InlineData("field", "ContactChangeData", "newValue", true)]
        [InlineData("field", "Remark", "newValue", false)]
        [InlineData("source", "SeaMainNumber", "Data", false)]
        [InlineData("source", "CargoManifest", "file", false)]
        [InlineData("AuthorizeStatus", "1", "IdNo", true)]
        [InlineData("AuthorizeStatus", "1", "UserName", true)]
        public void 依其他參數判斷個資(string optionName, string option, string name, bool expected)
        {
            var parameters = SystemLogParameters.Build(new Dictionary<string, object> { [optionName] = option, [name] = "內容A" });

            Assert.Equal(!expected, SystemLogParameters.DescribeForAi(parameters, "/Test/Index", out var hidden).Contains("內容A"));
            Assert.Equal(expected, hidden);
        }

        [Fact]
        public void 修改金額不是個資()
        {
            var parameters = SystemLogParameters.Build(new Dictionary<string, object> { ["FieldName"] = "Cod", ["NewValue"] = 1200 });

            Assert.Equal("FieldName=Cod; NewValue=1200", SystemLogParameters.DescribeForAi(parameters, "/ShipmentInboundRecord/UpdateAmount", out var hidden));
            Assert.False(hidden);
        }

        [Theory]
        [InlineData("/SeaTaxUpload/UploadFile", "taxType", "TPCT", "TPCT-台北貨櫃")]
        [InlineData("/ShipmentInboundProcess/UpdateProcessType", "ProcessType", "3", "退回現場")]
        [InlineData("/SearchCargo/AddProcess", "process_type", "3", "錯單公司名義收單")]
        [InlineData("/Site/ReconciliationLogistics/Upload", "company", "Ktj", "大榮")]
        [InlineData("/CompanySeaTax/SeaExcel", "Company", "Ktj", null)]
        [InlineData("/SeaClearance/SearchData", "Type", "IPOST", "高雄郵聯(億興)")]
        [InlineData("/SeaClearance/GetDetailAuthorizationForms", "type", "1", "收到正本")]
        [InlineData("/Income/IncomeReportExcel", "source", "sea", "海運")]
        [InlineData("/DownloadIncludeTax/ExportExcel", "Source", "3", "空運")]
        [InlineData("/ShipmentInboundProcess/UpdateProcessType", "ProcessType", "99", null)]
        [InlineData("/Test/Index", "Recipient", "3", null)]
        [InlineData(null, "ProcessType", null, null)]
        public void 固定選項換成畫面上的名稱(string path, string name, string value, string expected) => Assert.Equal(expected, SystemLogValueNames.Find(path, name, value));

        [Fact]
        public void 代號附上名稱或查詢的資料表()
        {
            var parameters = SystemLogParameters.Build(new Dictionary<string, object> { ["company"] = "Ktj", ["stepId"] = 2, ["id"] = 7 });

            Assert.Equal("company=Ktj（大榮）; stepId=2; id=7", SystemLogParameters.DescribeForAi(parameters, "/ReconciliationLogistics/Upload", out var hidden));
            Assert.False(hidden);
            Assert.Equal("company=大榮; stepId=2; id=7", SystemLogParameters.Describe(parameters, "/ReconciliationLogistics/Upload"));
            Assert.Equal(new[] { "stepId 是 jetf.dbo.Step 的 Id（步驟 StepName）" }, SystemLogParameters.FindLookups(parameters, "/ReconciliationLogistics/Upload"));
            Assert.Equal(new[] { "stepId 是 jetf.dbo.Step 的 Id（步驟 StepName）", "id 是 jetf.dbo.SeaClearanceDetail 的 Id（分提單號 TrackingNo）" }, SystemLogParameters.FindLookups(parameters, "/SeaClearance/GetDetail"));
        }

        [Fact]
        public void 參數限制長度()
        {
            Assert.Null(SystemLogParameters.Build(new Dictionary<string, object>()));
            Assert.Equal($"{new string('A', 200)}…（共 300 字）", (string)SystemLogParameters.Build(new Dictionary<string, object> { ["text"] = new string('A', 300) })["text"]);

            var many = Enumerable.Range(1, 60).ToDictionary(number => $"F{number}", _ => (object)new string('A', 100));
            Assert.StartsWith("F1、F2、", (string)SystemLogParameters.Build(many)["欄位過多"]);
        }

        [Fact]
        public async Task 錯誤紀錄包含最內層原因與發生位置()
        {
            var scope = new SystemLogScope { User = "tester", Path = "/A/B" };
            var error = await Assert.ThrowsAsync<ApplicationException>(ThrowAsync);

            var entry = SystemLogLayoutRenderer.Create(LogEventInfo.Create(LogLevel.Error, "Service.Services.DemoService", error, null, "查詢時發生錯誤"), scope);

            Assert.Equal(("log", "Error", "tester", "/A/B", "DemoService", "查詢時發生錯誤"), (entry.Type, entry.Level, entry.User, entry.Path, entry.Source, entry.Message));
            Assert.Equal(("InvalidOperationException", "原因 [個資]", "SystemLogTests.ThrowAsync"), (entry.ErrorType, entry.Error, entry.At));
            Assert.Equal((scope.RequestId, 1), (entry.RequestId, scope.ErrorCount));
            Assert.True(entry.Line > 0);

            var json = SystemLogWriter.ToJson(entry);
            Assert.DoesNotContain("\n", json);
            Assert.Contains("\"message\":\"查詢時發生錯誤\"", json);
            Assert.DoesNotContain("params", json);
        }

        [Fact]
        public void 連線錯誤保留有說明的例外()
        {
            var error = new Exception("外層", new System.Net.Http.HttpRequestException("無法連線到 example.test", new System.Net.Sockets.SocketException(10061)));

            var entry = SystemLogLayoutRenderer.Create(LogEventInfo.Create(LogLevel.Error, "Demo", error, null, "失敗"), null);

            Assert.Equal(("HttpRequestException", "無法連線到 example.test"), (entry.ErrorType, entry.Error));
        }

        private sealed class JsonSample
        {
            public List<JsonSampleItem> GridModel { get; set; }
        }

        private sealed class JsonSampleItem
        {
            public int Qty { get; set; }
        }

        [Fact]
        public void JSON轉換失敗時記錄欄位位置且不含內容()
        {
            var empty = Assert.Throws<Newtonsoft.Json.JsonSerializationException>(() => Newtonsoft.Json.JsonConvert.DeserializeObject<JsonSample>("{\"gridModel\":[{\"qty\":1},{\"qty\":null}]}"));

            var entry = CreateError(empty);

            Assert.Equal(("InvalidCastException", "JSON 欄位 gridModel[1].qty"), (entry.ErrorType, entry.ErrorDetail));

            var text = CreateError(new Newtonsoft.Json.JsonSerializationException("Error converting value \"測試姓名\"", "qty", 1, 1, new FormatException("格式錯誤")));
            Assert.Equal("JSON 欄位 qty", text.ErrorDetail);
            Assert.DoesNotContain("測試姓名", SystemLogWriter.ToJson(text));
        }

        [Fact]
        public void 外層例外只補充有內容的說明()
        {
            var cause = new InvalidOperationException("原因");
            var wrapped = new Exception("查詢失敗 0900000000", new Exception("An error occurred. See the inner exception for details.", new AggregateException(cause)));

            Assert.Equal(("原因", "查詢失敗 [個資]"), (CreateError(wrapped).Error, CreateError(wrapped).ErrorDetail));
            Assert.Null(CreateError(cause).ErrorDetail);
            Assert.DoesNotContain("errorDetail", SystemLogWriter.ToJson(CreateError(cause)));
        }

        /// <summary>逾時的訊息沒有代碼與預存程序名稱，要另外補上。</summary>
        [Theory]
        [InlineData(1205, "USP_Demo", 12, "SQL 錯誤 1205，USP_Demo 第 12 行")]
        [InlineData(-2, "", 0, "SQL 錯誤 -2")]
        public void 資料庫錯誤記錄代碼與預存程序(int number, string procedure, int line, string expected)
        {
            var error = SqlErrors.Create(number, procedure, line);

            Assert.Equal(("SqlException", expected), (CreateError(error).ErrorType, CreateError(error).ErrorDetail));
            Assert.Equal($"查詢失敗 → {expected}", CreateError(new Exception("查詢失敗", error)).ErrorDetail);
        }

        private static SystemLogEntry CreateError(Exception error) => SystemLogLayoutRenderer.Create(LogEventInfo.Create(LogLevel.Error, "Demo", error, null, "失敗"), null);

        [Fact]
        public void 依條件查詢並略過不完整的行()
        {
            using var directory = new TemporaryDirectory();
            WriteDay(directory, "2026-12-26", new SystemLogEntry { Time = "2026-12-26 23:59:59.999", Type = "request", User = "amy", Path = "/Old/Index" });
            var path = WriteDay(directory, "2026-12-27",
                new SystemLogEntry { Time = "2026-12-27 08:00:00.000", Level = "Info", Type = "login", User = "amy", Result = "失敗", Message = "驗證碼錯誤" },
                new SystemLogEntry { Time = "2026-12-27 09:00:00.000", Level = "Info", Type = "request", User = "Amy", Path = "/SeaTax/Upload", CostMs = 5000, RequestId = "r1" },
                new SystemLogEntry { Time = "2026-12-27 09:00:01.000", Level = "Fatal", Type = "log", User = "bob", Path = "/SeaTax/Upload", RequestId = "r1" });
            File.AppendAllText(path, "{\"time\":\"2026-12-27 10:00:00.000\",\"ty");
            Directory.CreateDirectory(directory.Combine("2026-12-28"));
            var service = new SystemLogQueryService(new SystemLogOptions { Directory = directory.Root });

            Assert.Equal(new[] { "2026-12-26", "2026-12-27" }, service.GetDates());
            Assert.Equal(3, Count(service, new SystemLogFilter()));
            Assert.Equal(2, Count(service, new SystemLogFilter { User = "amy" }));
            Assert.Equal(1, Count(service, new SystemLogFilter { Level = "Error" }));
            Assert.Equal(1, Count(service, new SystemLogFilter { Keyword = "驗證碼" }));
            Assert.Equal(2, Count(service, new SystemLogFilter { Path = "seatax" }));
            Assert.Equal(2, Count(service, new SystemLogFilter { RequestId = "r1" }));
            Assert.Equal(1, Count(service, new SystemLogFilter { MinCostMs = 5000 }));
            Assert.Equal(0, Count(service, new SystemLogFilter { MinCostMs = 5001 }));
            Assert.Equal(1, Count(service, new SystemLogFilter { Type = "login", Result = "失敗" }));
            Assert.Empty(new SystemLogQueryService(new SystemLogOptions { Directory = directory.Combine("沒有") }).GetDates());
        }

        /// <summary>AI 查詢時網站仍在寫入同一個檔案。</summary>
        [Fact]
        public void 寫入期間可以讀取()
        {
            using var directory = new TemporaryDirectory();
            var path = WriteDay(directory, "2026-12-27", new SystemLogEntry { Time = "2026-12-27 08:00:00.000" });
            using var writer = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
            var service = new SystemLogQueryService(new SystemLogOptions { Directory = directory.Root });

            foreach (var _ in service.Read(Day(new SystemLogFilter()), CancellationToken.None))
            {
                writer.Write(Encoding.UTF8.GetBytes(SystemLogWriter.ToJson(new SystemLogEntry { Time = "2026-12-27 09:00:00.000" }) + "\n"));
                writer.Flush();
                break;
            }

            Assert.Equal(2, Count(service, new SystemLogFilter()));
        }

        private static int Count(SystemLogQueryService service, SystemLogFilter filter) => service.Read(Day(filter), CancellationToken.None).Count();

        private static SystemLogFilter Day(SystemLogFilter filter)
        {
            filter.From = new DateTime(2026, 12, 27);
            filter.To = new DateTime(2026, 12, 28);
            return filter;
        }

        private static string WriteDay(TemporaryDirectory directory, string date, params SystemLogEntry[] entries)
        {
            Directory.CreateDirectory(directory.Combine(date));
            var path = Path.Combine(directory.Root, date, $"{date}_System.jsonl");
            File.WriteAllText(path, string.Concat(entries.Select(entry => SystemLogWriter.ToJson(entry) + "\n")));
            return path;
        }

        private static async Task ThrowAsync()
        {
            await Task.Yield();
            try
            {
                throw new InvalidOperationException("原因 0900000000");
            }
            catch (InvalidOperationException ex)
            {
                throw new ApplicationException("外層", ex);
            }
        }
    }
}
