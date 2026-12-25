using JETFTAX.Infrastructure;
using JETFTAX.Tests.Support;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq;
using Xunit;

namespace JETFTAX.Tests
{
    /// <summary>
    /// 前端 JSON 轉成 Action 參數的規則。預期值為升級前 MVC 5 的實際結果，不可改變，
    /// 尤其是不會報錯、只會讓金額、日期或清單內容改變的情況。
    /// </summary>
    public class JsonBindingTests
    {
        [Theory]
        [InlineData("0.1", "0.1")]
        [InlineData("12.50", "12.50")]
        [InlineData("\"12.50\"", "12.50")]
        [InlineData("-5", "-5")]
        [InlineData("1e3", "1000")]
        [InlineData("\" 12 \"", "12")]
        [InlineData("1234567890123456.78", "1234567890123456.78")]
        [InlineData("0.30000000000000004", "0.30000000000000004")]
        public void 金額不失去精確度(string json, string expected)
        {
            var value = Assert.IsType<decimal>(Value<decimal?>(json));

            Assert.Equal(expected, value.ToString(CultureInfo.InvariantCulture));
        }

        [Theory]
        [InlineData("3", 3)]
        [InlineData("\"3\"", 3)]
        [InlineData("3.0", 3)]
        [InlineData("3.7", 4)] // 數字小數會進位，文字小數則視為錯誤。
        [InlineData("true", 1)]
        public void 整數(string json, int expected) => Assert.Equal(expected, Value<int?>(json));

        [Fact]
        public void 長整數不失去精確度() => Assert.Equal(9007199254740993L, Value<long?>("9007199254740993"));

        [Theory]
        [InlineData("true", true)]
        [InlineData("\"true\"", true)]
        [InlineData("\"True\"", true)]
        [InlineData("1", true)]
        [InlineData("false", false)]
        [InlineData("0", false)]
        public void 布林(string json, bool expected) => Assert.Equal(expected, Value<bool?>(json));

        [Theory]
        [InlineData("5")]
        [InlineData("\"5\"")]
        [InlineData("\"Friday\"")]
        [InlineData("\"friday\"")]
        public void 列舉可用數字或名稱(string json) => Assert.Equal(DayOfWeek.Friday, Value<DayOfWeek?>(json));

        [Fact]
        public void 未定義的列舉數字仍會保留() => Assert.Equal((DayOfWeek)99, Value<DayOfWeek?>("99"));

        [Theory]
        [InlineData("2026-01-05", "2026-01-05 00:00")]
        [InlineData("2026/01/05", "2026-01-05 00:00")]
        [InlineData("2026/1/5 14:30", "2026-01-05 14:30")]
        [InlineData("2026-01-05T14:30:00", "2026-01-05 14:30")]
        public void 沒有時區的日期維持原時間(string text, string expected)
            => Assert.Equal(expected, Value<DateTime?>($"\"{text}\"").Value.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));

        [Theory]
        [InlineData("2026-01-04T16:00:00.000Z")]
        [InlineData("2026-01-05T00:00:00+08:00")]
        public void 有時區的日期轉為主機時間(string text)
        {
            // AngularJS 直接送出 Date 時使用此格式；若未轉換，日期會少一天。
            var value = Value<DateTime?>($"\"{text}\"").Value;

            Assert.Equal(new DateTime(2026, 1, 4, 16, 0, 0, DateTimeKind.Utc).ToLocalTime(), value);
            Assert.Equal(DateTimeKind.Local, value.Kind);
        }

        [Theory]
        [InlineData("2026-01-05")]
        [InlineData("2026-01-05T14:30:00")]
        [InlineData("2026-01-04T16:00:00.000Z")]
        [InlineData("/Date(1767542400000)/")]
        [InlineData("  前後空白 ")]
        [InlineData("<b>&'")]
        [InlineData("")]
        public void 文字欄位維持原內容(string text) => Assert.Equal(text, Value<string>($"\"{text}\""));

        [Theory]
        [InlineData("123", "123")]
        [InlineData("1.50", "1.50")]
        [InlineData("12345678901", "12345678901")]
        [InlineData("true", "True")]
        public void 文字欄位可接收數字與布林(string json, string expected) => Assert.Equal(expected, Value<string>(json));

        [Theory]
        [InlineData(typeof(decimal?), "\"1,234.5\"")]
        [InlineData(typeof(decimal?), "\"abc\"")]
        [InlineData(typeof(int?), "\"3.7\"")]
        [InlineData(typeof(int?), "2147483648")]
        [InlineData(typeof(bool?), "\"1\"")]
        [InlineData(typeof(bool?), "\"on\"")]
        [InlineData(typeof(DayOfWeek?), "\"abc\"")]
        [InlineData(typeof(DateTime?), "\"20260105\"")]
        [InlineData(typeof(DateTime?), "\"/Date(1767542400000)/\"")]
        public void 無法轉換的內容為空值並記錄錯誤(Type type, string json)
        {
            var request = ActionRequest.Json($"{{\"value\":{json}}}");

            Assert.Null(request.Bind(type, "value"));
            Assert.Equal("value", Assert.Single(request.State, entry => entry.Value.Errors.Count > 0).Key);
        }

        [Theory]
        [InlineData(typeof(int?))]
        [InlineData(typeof(decimal?))]
        [InlineData(typeof(bool?))]
        [InlineData(typeof(DateTime?))]
        [InlineData(typeof(DayOfWeek?))]
        public void 空字串與null都是空值且不算錯誤(Type type)
        {
            foreach (var json in new[] { "\"\"", "null" })
            {
                var request = ActionRequest.Json($"{{\"value\":{json}}}");
                Assert.Null(request.Bind(type, "value"));
                Assert.True(request.State.IsValid);
            }
        }

        [Fact]
        public void 不可為空的欄位無法轉換時使用預設值並繼續()
        {
            foreach (var json in new[] { "\"\"", "null", "\"abc\"" })
            {
                var model = Model($"{{\"Price\":{json},\"Name\":\"甲\"}}", out var state);

                Assert.Equal((0m, "甲"), (model.Price, model.Name));
                Assert.Equal("Price", Assert.Single(state, entry => entry.Value.Errors.Count > 0).Key);
            }
        }

        [Fact]
        public void 空陣列為空值而null為空清單()
        {
            // 與直覺相反，Service 內的空值判斷以此為準。
            var empty = Model("{\"Items\":[],\"Ids\":[],\"Child\":{}}", out _);
            Assert.Null(empty.Items);
            Assert.Null(empty.Ids);
            Assert.Null(empty.Child);

            var none = Model("{\"Items\":null,\"Ids\":null,\"Child\":null}", out _);
            Assert.Empty(none.Items);
            Assert.Null(none.Ids);
            Assert.Null(none.Child);
        }

        [Fact]
        public void 清單內容()
        {
            Assert.Equal(new[] { 1, 2 }, Value<List<int>>("[1,\"2\"]"));
            Assert.Equal(new[] { 1 }, Value<List<int>>("1"));
            Assert.Equal(new[] { "A", null, "C" }, Value<List<string>>("[\"A\",null,\"C\"]"));
            Assert.Equal(new[] { "一", null, "三" }, Model("{\"Items\":[{\"Name\":\"一\"},null,{\"Name\":\"三\"}]}", out _).Items.Select(item => item?.Name));
        }

        [Fact]
        public void 最外層為陣列時繫結到清單參數()
        {
            var items = ActionRequest.Json("[{\"Name\":\"一\"},{\"Name\":\"二\"}]").Bind<List<RequestModel>>("items");

            Assert.Equal(new[] { "一", "二" }, items.Select(item => item.Name));
            Assert.Equal(new[] { 1, 2 }, ActionRequest.Json("[1,2]").Bind<List<int>>("ids"));
        }

        [Fact]
        public void 繫結巢狀物件陣列日期與列舉()
        {
            const string json = "{\"name\":\"測試\",\"Amount\":\"1200\",\"when\":\"2026-01-05\",\"day\":5,\"child\":{\"Name\":\"下層\"},\"Items\":[{\"Name\":\"一\"},{\"Name\":\"二\"}],\"Ids\":[1,2]}";

            var model = Model(json, out _);

            Assert.Equal(("測試", 1200, new DateTime(2026, 1, 5), DayOfWeek.Friday), (model.Name, model.Amount, model.When, model.Day));
            Assert.Equal("下層", model.Child.Name);
            Assert.Equal(new[] { "一", "二" }, model.Items.ConvertAll(item => item.Name));
            Assert.Equal(new[] { 1, 2 }, model.Ids);
        }

        [Fact]
        public void JSON欄位可分別繫結到多個參數()
        {
            var request = ActionRequest.Json("{\"trackingNo\":\"A1\",\"count\":3}");

            Assert.Equal("A1", request.Bind<string>("trackingNo"));
            Assert.Equal(3, request.Bind<int>("COUNT"));
            Assert.Null(request.Bind<string>("missing"));
        }

        [Fact]
        public void 以參數名稱包住的物件也可繫結()
            => Assert.Equal("甲", Model("{\"request\":{\"Name\":\"甲\"}}", out _).Name);

        [Fact]
        public void 多餘的欄位會忽略且欄位名稱不分大小寫()
        {
            var model = Model("{\"NAME\":\"甲\",\"unknown\":{\"a\":[1]}}", out var state);

            Assert.Equal("甲", model.Name);
            Assert.True(state.IsValid);
        }

        [Theory]
        [InlineData("")]
        [InlineData("null")]
        [InlineData("{}")]
        public void 沒有內容時Model仍會建立(string json) => Assert.Null(Model(json, out _).Name);

        [Fact]
        public void 必填與長度驗證會記錄在ModelState()
        {
            var request = ActionRequest.Json("{\"Code\":\"12345\"}");
            request.Bind<ValidatedModel>("request");

            Assert.Equal(new[] { "Code", "Title" }, request.State.Where(entry => entry.Value.Errors.Count > 0).Select(entry => entry.Key).OrderBy(key => key, StringComparer.Ordinal));
        }

        [Fact]
        public void 格式錯誤的JSON會中斷要求()
            => Assert.Throws<ArgumentException>(() => Model("{\"Name\":\"甲\"", out _));

        [Fact]
        public void 非JSON要求交由其他來源處理()
        {
            var context = new ValueProviderFactoryContext(EmptyController.Context(FakeHttp.Create(method: "POST", contentType: "application/x-www-form-urlencoded")));
            Assert.True(new CustomJsonValueProviderFactory().CreateValueProviderAsync(context).IsCompletedSuccessfully);
            Assert.Empty(context.ValueProviders);
        }

        [Fact]
        public void 大型內容不受預設長度限制()
        {
            var text = new string('字', 5_000_000);
            Assert.Equal(text, Value<string>($"\"{text}\""));
        }

        /// <summary>依每個 Action 的實際參數送出範例 JSON，確認所有欄位都收到相同內容。</summary>
        [Fact]
        public void 全部Action都能收到JSON的每個欄位()
        {
            var errors = new List<string>();
            var count = 0;
            foreach (var action in SiteActions.WithParameters
                .Where(action => !action.IsDefined(typeof(HttpGetAttribute), true) && !RequestSample.HasFile(action)))
            {
                count++;
                var sample = RequestSample.Create(action);
                foreach (var body in new[] { sample, RequestSample.Flatten(sample) })
                {
                    errors.AddRange(RequestSample.Differences(sample, ActionRequest.Json(body.ToString()).Bind(action))
                        .Select(difference => $"{action.ReflectedType.Name}.{action.Name}：{difference}"));
                }
            }

            Assert.True(count > 250, $"只檢查到 {count} 個 Action");
            Assert.Empty(errors.Distinct());
        }

        private static T Value<T>(string json) => ActionRequest.Json($"{{\"value\":{json}}}").Bind<T>("value");

        private static RequestModel Model(string json, out ModelStateDictionary state)
        {
            var request = ActionRequest.Json(json);
            state = request.State;
            return request.Bind<RequestModel>("request");
        }

        /// <summary>繫結測試用的要求模型。</summary>
        public sealed class RequestModel
        {
            /// <summary>名稱。</summary>
            public string Name { get; set; }

            /// <summary>數量。</summary>
            public int? Amount { get; set; }

            /// <summary>金額。</summary>
            public decimal Price { get; set; }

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

        /// <summary>驗證測試用的要求模型。</summary>
        public sealed class ValidatedModel
        {
            /// <summary>必填欄位。</summary>
            [Required]
            public string Title { get; set; }

            /// <summary>限制長度的欄位。</summary>
            [StringLength(3)]
            public string Code { get; set; }
        }
    }
}
