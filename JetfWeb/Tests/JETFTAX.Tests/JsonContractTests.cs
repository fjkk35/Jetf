using JETFTAX.Infrastructure;
using JETFTAX.Tests.Support;
using System;
using System.Collections.Generic;
using System.Web.Mvc;
using Xunit;

namespace JETFTAX.Tests
{
    /// <summary>前端依賴的 JSON 輸出與 JSON 參數繫結規則。升級到 ASP.NET Core 後結果必須相同。</summary>
    public class JsonContractTests
    {
        [Fact]
        public void 輸出保留屬性大小寫與空值()
            => Assert.Equal("{\"Success\":true,\"dlvInv\":null,\"Count\":3,\"Amount\":12.50}",
                Write(new { Success = true, dlvInv = (string)null, Count = 3, Amount = 12.50m }));

        [Fact]
        public void 日期輸出為前端解析的毫秒格式()
        {
            var utc = new DateTime(2026, 1, 5, 0, 0, 0, DateTimeKind.Utc);
            Assert.Equal("{\"Time\":\"\\/Date(1767571200000)\\/\"}", Write(new { Time = utc }));

            // 資料庫讀出的日期沒有時區資訊，會先視為伺服器當地時間。
            var unspecified = DateTime.SpecifyKind(utc.ToLocalTime(), DateTimeKind.Unspecified);
            Assert.Equal("{\"Time\":\"\\/Date(1767571200000)\\/\"}", Write(new { Time = unspecified }));
        }

        [Fact]
        public void 列舉輸出為數字() => Assert.Equal("{\"Day\":5}", Write(new { Day = DayOfWeek.Friday }));

        [Fact]
        public void 中文不跳脫而HTML符號跳脫()
            => Assert.Equal("{\"Text\":\"測試\\u003cb\\u003e\\u0026\\u0027\\\"\"}", Write(new { Text = "測試<b>&'\"" }));

        [Fact]
        public void 字典輸出為物件()
            => Assert.Equal("{\"a\":1,\"B\":[1,2]}", Write(new Dictionary<string, object> { ["a"] = 1, ["B"] = new[] { 1, 2 } }));

        [Fact]
        public void 繫結巢狀物件陣列日期與列舉()
        {
            const string json = "{\"name\":\"測試\",\"Amount\":\"1200\",\"when\":\"2026-01-05\",\"day\":5,\"child\":{\"Name\":\"下層\"},\"Items\":[{\"Name\":\"一\"},{\"Name\":\"二\"}],\"Ids\":[1,2]}";

            var model = (RequestModel)Bind(typeof(RequestModel), "request", json);

            Assert.Equal(("測試", 1200, new DateTime(2026, 1, 5), DayOfWeek.Friday), (model.Name, model.Amount, model.When, model.Day));
            Assert.Equal("下層", model.Child.Name);
            Assert.Equal(new[] { "一", "二" }, model.Items.ConvertAll(item => item.Name));
            Assert.Equal(new[] { 1, 2 }, model.Ids);
        }

        [Fact]
        public void JSON欄位可分別繫結到多個參數()
        {
            const string json = "{\"trackingNo\":\"A1\",\"count\":3}";

            Assert.Equal("A1", Bind(typeof(string), "trackingNo", json));
            Assert.Equal(3, Bind(typeof(int), "COUNT", json));
        }

        [Fact]
        public void 以參數名稱包住的物件也可繫結()
            => Assert.Equal("甲", ((RequestModel)Bind(typeof(RequestModel), "request", "{\"request\":{\"Name\":\"甲\"}}")).Name);

        [Fact]
        public void 空字串繫結為空值()
        {
            var model = (RequestModel)Bind(typeof(RequestModel), "request", "{\"Name\":\"\",\"Amount\":null}");
            Assert.Null(model.Name);
            Assert.Null(model.Amount);
        }

        [Fact]
        public void 非JSON要求交由其他來源處理()
        {
            var context = EmptyController.CreateContext(new FakeHttpContext(method: "POST", contentType: "application/x-www-form-urlencoded", body: "a=1"));
            Assert.Null(new CustomJsonValueProviderFactory().GetValueProvider(context));
        }

        [Fact]
        public void 大型內容不受預設長度限制()
        {
            var text = new string('字', 5_000_000);
            Assert.Equal(text, Bind(typeof(string), "text", $"{{\"text\":\"{text}\"}}"));
        }

        [Fact]
        public void 輸出不限制長度且允許GET要求()
        {
            var text = new string('字', 5_000_000);
            Assert.Equal($"{{\"Text\":\"{text}\"}}", Write(new { Text = text }));
        }

        private static string Write(object data)
        {
            var http = new FakeHttpContext();
            var context = EmptyController.CreateContext(http);
            ((EmptyController)context.Controller).WriteJson(data).ExecuteResult(context);
            Assert.Equal("application/json", http.Response.ContentType);
            return http.Output;
        }

        private static object Bind(Type type, string name, string json)
        {
            var context = EmptyController.CreateContext(new FakeHttpContext(method: "POST", contentType: "application/json; charset=utf-8", body: json));
            var provider = new CustomJsonValueProviderFactory().GetValueProvider(context);
            return new DefaultModelBinder().BindModel(context, new ModelBindingContext
            {
                ModelMetadata = ModelMetadataProviders.Current.GetMetadataForType(null, type),
                // 與 MVC 相同：找不到參數名稱的前綴時，改由最上層屬性繫結。
                ModelName = provider.ContainsPrefix(name) ? name : string.Empty,
                ValueProvider = provider
            });
        }

        /// <summary>繫結測試用的要求模型。</summary>
        public sealed class RequestModel
        {
            /// <summary>名稱。</summary>
            public string Name { get; set; }

            /// <summary>金額。</summary>
            public int? Amount { get; set; }

            /// <summary>日期。</summary>
            public DateTime When { get; set; }

            /// <summary>星期。</summary>
            public DayOfWeek Day { get; set; }

            /// <summary>巢狀物件。</summary>
            public RequestModel Child { get; set; }

            /// <summary>物件清單。</summary>
            public List<RequestModel> Items { get; set; }

            /// <summary>數字清單。</summary>
            public int[] Ids { get; set; }
        }
    }
}
