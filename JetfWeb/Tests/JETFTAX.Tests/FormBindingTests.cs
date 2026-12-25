using JETFTAX.Tests.Support;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using Xunit;

namespace JETFTAX.Tests
{
    /// <summary>
    /// 表單、網址參數與上傳檔案轉成 Action 參數的規則。記錄 MVC 5 的實際結果，升級到 ASP.NET Core 後結果必須相同。
    /// 表單與網址參數的內容都是文字，部分結果與 JSON 不同。
    /// </summary>
    public class FormBindingTests
    {
        [Theory]
        [InlineData(typeof(int?), "3", "3")]
        [InlineData(typeof(int?), " 3 ", "3")]
        [InlineData(typeof(decimal?), "0.1", "0.1")]
        [InlineData(typeof(decimal?), "12.50", "12.50")]
        [InlineData(typeof(decimal?), "1e3", "1000")]
        [InlineData(typeof(bool?), "true", "True")]
        [InlineData(typeof(bool?), "False", "False")]
        [InlineData(typeof(DayOfWeek?), "5", "Friday")]
        [InlineData(typeof(DayOfWeek?), "friday", "Friday")]
        [InlineData(typeof(DayOfWeek?), "99", "99")]
        public void 數字布林與列舉(Type type, string text, string expected)
            => AssertBoth(text, request => Assert.Equal(expected, Convert.ToString(request.Bind(type, "value"), CultureInfo.InvariantCulture)));

        [Theory]
        [InlineData("2026-01-05", "2026-01-05 00:00")]
        [InlineData("2026/1/5", "2026-01-05 00:00")]
        [InlineData("2026/1/5 14:30", "2026-01-05 14:30")]
        [InlineData("2026-01-05T14:30:00", "2026-01-05 14:30")]
        [InlineData("05/01/2026", "2026-05-01 00:00")] // 月份在前。
        public void 沒有時區的日期維持原時間(string text, string expected)
            => AssertBoth(text, request => Assert.Equal(expected, request.Bind<DateTime?>("value").Value.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)));

        [Fact]
        public void 有時區的日期轉為主機時間()
            => AssertBoth("2026-01-04T16:00:00.000Z", request =>
                Assert.Equal(new DateTime(2026, 1, 4, 16, 0, 0, DateTimeKind.Utc).ToLocalTime(), request.Bind<DateTime?>("value")));

        [Theory]
        [InlineData(typeof(int?), "3.7")]
        [InlineData(typeof(int?), "3.0")]
        [InlineData(typeof(int?), "1,234")]
        [InlineData(typeof(int?), "2147483648")]
        [InlineData(typeof(decimal?), "1,234.5")]
        [InlineData(typeof(bool?), "1")]
        [InlineData(typeof(bool?), "on")]
        [InlineData(typeof(DateTime?), "20260105")]
        [InlineData(typeof(DateTime?), "Mon Jan 05 2026 00:00:00 GMT+0800 (台北標準時間)")] // FormData 直接加入 Date 時的內容。
        [InlineData(typeof(List<int>), "1,2")]
        public void 無法轉換的內容會記錄錯誤(Type type, string text)
            => AssertBoth(text, request =>
            {
                var value = request.Bind(type, "value");

                Assert.True(value == null || value is List<int> list && list.Count == 0);
                Assert.False(request.State.IsValid);
            });

        [Theory]
        [InlineData(typeof(int?))]
        [InlineData(typeof(decimal?))]
        [InlineData(typeof(bool?))]
        [InlineData(typeof(DateTime?))]
        [InlineData(typeof(DayOfWeek?))]
        public void 空白內容為空值但null與undefined文字視為錯誤(Type type)
        {
            AssertBoth("", request =>
            {
                Assert.Null(request.Bind(type, "value"));
                Assert.True(request.State.IsValid);
            });

            // FormData 加入 null 或 undefined 時，會送出這些文字。
            foreach (var text in new[] { "null", "undefined" })
            {
                AssertBoth(text, request =>
                {
                    Assert.Null(request.Bind(type, "value"));
                    Assert.False(request.State.IsValid);
                });
            }
        }

        [Theory]
        [InlineData("")]
        [InlineData(" 前後空白 ")]
        [InlineData("null")]
        [InlineData("undefined")]
        [InlineData("<b>&'+%")]
        [InlineData("A,B")]
        public void 文字參數維持原內容(string text) => AssertBoth(text, request => Assert.Equal(text, request.Bind<string>("value")));

        [Fact]
        public void 空白文字在Model內為null而直接作為參數時為空字串()
        {
            // ASP.NET Core 預設兩者都是 null，直接使用參數呼叫 Trim 等方法的 Action 會因此出錯。
            var fields = Fields("Name=");

            Assert.Null(Model(fields).Name);
            Assert.Equal("", ActionRequest.Form(fields).Bind<string>("Name"));
            Assert.Null(ActionRequest.Form(fields).Bind<string>("missing"));
        }

        [Fact]
        public void 不可為空的欄位留空時使用預設值並記錄錯誤()
        {
            var request = ActionRequest.Form(Fields("Name=甲&Price=&When="));
            var model = request.Bind<JsonBindingTests.RequestModel>("request");

            Assert.Equal(("甲", 0m, default(DateTime)), (model.Name, model.Price, model.When));
            Assert.Equal(new[] { "Price", "When" }, request.State.Where(entry => entry.Value.Errors.Count > 0).Select(entry => entry.Key).OrderBy(key => key, StringComparer.Ordinal));
        }

        [Theory]
        [InlineData("ids=1&ids=2")] // jQuery traditional 與 FormData 重複加入。
        [InlineData("ids[0]=1&ids[1]=2")]
        public void 數字清單(string fields)
        {
            Assert.Equal(new[] { 1, 2 }, ActionRequest.Form(Fields(fields)).Bind<List<int>>("ids"));
            Assert.Equal(new[] { 1, 2 }, ActionRequest.Query(Fields(fields)).Bind<List<int>>("ids"));
        }

        [Fact]
        public void jQuery中括號格式只適用於表單()
        {
            var ids = Fields("ids[]=1&ids[]=2");
            Assert.Equal(new[] { 1, 2 }, ActionRequest.Form(ids).Bind<List<int>>("ids"));
            Assert.Null(ActionRequest.Query(ids).Bind<List<int>>("ids"));

            var name = Fields("request[Name]=甲");
            Assert.Equal("甲", Model(name).Name);
            Assert.Null(ActionRequest.Query(name).Bind<JsonBindingTests.RequestModel>("request").Name);
        }

        [Fact]
        public void 沒有送出清單時為null且空白項目會保留()
        {
            Assert.Null(ActionRequest.Form(Fields("other=1")).Bind<List<string>>("ids"));
            Assert.Equal(new[] { "A", "", "C" }, ActionRequest.Form(Fields("ids=A&ids=&ids=C")).Bind<List<string>>("ids"));
        }

        [Theory]
        [InlineData("Items[0][Name]=一&Items[1][Name]=二&Child[Name]=下層")]
        [InlineData("Items[0].Name=一&Items[1].Name=二&Child.Name=下層")]
        public void 巢狀物件與物件清單(string fields)
        {
            var model = Model(Fields(fields));

            Assert.Equal("下層", model.Child.Name);
            Assert.Equal(new[] { "一", "二" }, model.Items.Select(item => item.Name));
        }

        [Fact]
        public void 清單編號不連續時只保留中斷前的內容()
            => Assert.Equal(new[] { "一" }, Model(Fields("Items[0].Name=一&Items[2].Name=三")).Items.Select(item => item.Name));

        [Fact]
        public void 同名欄位使用第一個內容()
        {
            Assert.Equal("A", ActionRequest.Form(Fields("value=A&value=B")).Bind<string>("value"));
            // Html.CheckBox 勾選時會另外送出隱藏欄位的 false。
            Assert.True(ActionRequest.Form(Fields("value=true&value=false")).Bind<bool>("value"));
        }

        [Fact]
        public void 欄位名稱不分大小寫() => Assert.Equal(1, ActionRequest.Form(Fields("VALUE=1")).Bind<int?>("value"));

        [Fact]
        public void 路由的id優先於網址參數而網址參數優先於JSON()
        {
            Assert.Equal(1, ActionRequest.Query(Fields("id=2"), routeId: "1").Bind<int?>("id"));
            Assert.Equal("網址", ActionRequest.Json("{\"value\":\"內容\"}", Fields("value=網址")).Bind<string>("value"));
        }

        [Fact]
        public void 上傳檔案可與其他欄位一起接收()
        {
            var request = ActionRequest.Form(Fields("type=A"), new FakeFile("file", "a.xlsx"));

            Assert.Equal("a.xlsx", request.Bind<HttpPostedFileBase>("file").FileName);
            Assert.Equal("A", request.Bind<string>("type"));
        }

        [Fact]
        public void 多個上傳檔案依順序接收()
        {
            var request = ActionRequest.Form(Fields(""), new FakeFile("files", "a.xlsx"), new FakeFile("files", "b.xlsx"));

            Assert.Equal(new[] { "a.xlsx", "b.xlsx" }, request.Bind<HttpPostedFileBase[]>("files").Select(file => file.FileName));
        }

        [Fact]
        public void 沒有選擇檔案時為null()
        {
            Assert.Null(ActionRequest.Form(Fields("type=A")).Bind<HttpPostedFileBase>("file"));
            Assert.Null(ActionRequest.Form(Fields("type=A"), new FakeFile("file", "", "")).Bind<HttpPostedFileBase>("file"));
            Assert.Null(ActionRequest.Form(Fields("type=A")).Bind<HttpPostedFileBase[]>("files"));
        }

        /// <summary>依每個 Action 的實際參數送出表單及上傳檔案，確認所有欄位都收到相同內容。</summary>
        [Fact]
        public void 全部Action都能收到表單的每個欄位()
        {
            var errors = new List<string>();
            var uploads = 0;
            var actions = SiteActions.WithParameters.Where(action => !action.IsDefined(typeof(HttpGetAttribute), true)).ToList();
            foreach (var action in actions)
            {
                var sample = RequestSample.Create(action);
                var fields = RequestSample.SplitFiles(action, sample, out var files);
                if (files.Length > 0) uploads++;
                foreach (var content in new[] { fields, RequestSample.Flatten(fields) })
                foreach (var jquery in new[] { true, false })
                {
                    errors.AddRange(RequestSample.Differences(sample, ActionRequest.Form(RequestSample.ToFields(content, jquery), files).Bind(action))
                        .Select(difference => $"{action.ReflectedType.Name}.{action.Name}：{difference}"));
                }
            }

            Assert.True(actions.Count > 300 && uploads > 45, $"只檢查到 {actions.Count} 個 Action，其中 {uploads} 個有上傳檔案");
            Assert.Empty(errors.Distinct());
        }

        /// <summary>網址參數無法表示巢狀物件，因此只檢查簡單欄位與清單。</summary>
        [Fact]
        public void 全部Action都能收到網址參數的每個欄位()
        {
            var errors = new List<string>();
            var actions = SiteActions.WithParameters.Where(action => !RequestSample.HasFile(action)).ToList();
            foreach (var action in actions)
            {
                var sample = RequestSample.WithoutNested(RequestSample.Create(action));
                errors.AddRange(RequestSample.Differences(sample, ActionRequest.Query(RequestSample.ToFields(RequestSample.Flatten(sample), jquery: false)).Bind(action))
                    .Select(difference => $"{action.ReflectedType.Name}.{action.Name}：{difference}"));
            }

            Assert.True(actions.Count > 300, $"只檢查到 {actions.Count} 個 Action");
            Assert.Empty(errors);
        }

        private static NameValueCollection Fields(string text) => HttpUtility.ParseQueryString(text);

        private static JsonBindingTests.RequestModel Model(NameValueCollection fields) => ActionRequest.Form(fields).Bind<JsonBindingTests.RequestModel>("request");

        /// <summary>表單與網址參數的結果相同。</summary>
        private static void AssertBoth(string value, Action<ActionRequest> assert)
        {
            var fields = new NameValueCollection { { "value", value } };
            assert(ActionRequest.Form(fields));
            assert(ActionRequest.Query(fields));
        }
    }
}
