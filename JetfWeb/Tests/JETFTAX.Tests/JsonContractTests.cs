using JETFTAX.Tests.Support;
using System;
using System.Collections.Generic;
using Xunit;

namespace JETFTAX.Tests
{
    /// <summary>前端依賴的 JSON 輸出規則。升級到 ASP.NET Core 後結果必須相同。</summary>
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
    }
}
