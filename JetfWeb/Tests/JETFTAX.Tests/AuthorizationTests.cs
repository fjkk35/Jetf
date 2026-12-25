using JETFTAX.Controllers;
using JETFTAX.Extensions;
using JETFTAX.Infrastructure;
using JETFTAX.Tests.Support;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Service.EnumTax;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Reflection;
using Xunit;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Tests
{
    /// <summary>登入狀態、功能權限與登入逾時的回應。</summary>
    public class AuthorizationTests
    {
        private static readonly Authority Required = System.Enum.GetValues(typeof(Authority)).Cast<Authority>().First();

        [Fact]
        public void 未登入的頁面要求導向登入頁()
        {
            var result = Assert.IsType<RedirectResult>(Run(new SessionAuthorizeFilter(), FakeHttp.Create()).Result);
            Assert.Equal("/Account/Login", result.Url);
        }

        [Fact]
        public void 未登入的AJAX要求回傳401與登入網址()
        {
            var http = FakeHttp.Create().AsAjax();
            var context = Run(new SessionAuthorizeFilter(), http);
            var output = context.Result.Execute(context);

            Assert.Equal(401, http.Response.StatusCode);
            Assert.Equal("/Account/Login", http.Response.Headers["X-Login-Redirect"].ToString());
            Assert.Equal("{\"Success\":false,\"Message\":\"登入逾時，請重新登入。\",\"Redirect\":\"/Account/Login\",\"data\":\"[]\"}", output);
        }

        [Fact]
        public void 已登入可通過全站檢查但功能仍需權限()
        {
            var attribute = new UserAuthorizeAttribute(Required);

            Assert.False(Allowed(attribute, FakeHttp.Create()));
            Assert.False(Allowed(attribute, FakeHttp.Create().SignIn()));
            Assert.True(Allowed(attribute, FakeHttp.Create().SignIn(Required.ToString())));
            Assert.True(Allowed(new SessionAuthorizeFilter(), FakeHttp.Create().SignIn()));
        }

        [Fact]
        public void 沒有權限導向拒絕頁而非登入頁()
        {
            var filter = new UserAuthorizeAttribute(Required);
            var denied = Run(filter, FakeHttp.Create().SignIn());

            var route = Assert.IsType<RedirectToRouteResult>(denied.Result).RouteValues;
            Assert.Equal(("AccessDenied", "Index"), ((string)route["controller"], (string)route["action"]));
            Assert.IsType<RedirectResult>(Run(filter, FakeHttp.Create()).Result);
        }

        [Fact]
        public void 具有其中一項權限即可使用()
        {
            var other = System.Enum.GetValues(typeof(Authority)).Cast<Authority>().Last();
            Assert.True(Allowed(new UserAuthorizeAttribute(Required, other), FakeHttp.Create().SignIn(other.ToString())));
        }

        [Fact]
        public void 允許匿名的Action不檢查登入與權限()
        {
            Assert.Null(Run(new SessionAuthorizeFilter(), FakeHttp.Create(), nameof(AccountController.LogOff)).Result);
            Assert.Null(Run(new UserAuthorizeAttribute(Required), FakeHttp.Create(), nameof(AccountController.LogOff)).Result);
        }

        [Fact]
        public void Session只存文字且權限可還原()
        {
            var http = FakeHttp.Create().SignIn("A", "B");

            Assert.Equal("[\"A\",\"B\"]", http.Session.GetString("user_auth"));
            Assert.Equal(new[] { "A", "B" }, new MvcCurrentUser(http).Authorities);

            new MvcCurrentUser(http).SignIn("tester", "測試人員", null, null);
            Assert.Empty(new MvcCurrentUser(http).Authorities);
        }

        [Fact]
        public void 登出後立即失效()
        {
            var http = FakeHttp.Create().SignIn(Required.ToString());
            var user = new MvcCurrentUser(http);
            Assert.True(user.HasAuthority(Required));
            Assert.Equal(new[] { "Search" }, user.Partners);

            user.SignOut();

            Assert.False(user.IsAuthenticated);
            Assert.False(user.HasAuthority(Required));
            Assert.Empty(user.Authorities);
            Assert.Equal("Unknown", http.GetLogUserId());
        }

        [Fact]
        public void 外部系統登入狀態保存在各自的Session()
        {
            var http = FakeHttp.Create();
            new MvcExternalSessionStore(http).Set("key", "value");

            Assert.Equal("value", new MvcExternalSessionStore(http).Get<string>("key"));
            Assert.Null(new MvcExternalSessionStore(FakeHttp.Create()).Get<string>("key"));
            Assert.Null(new MvcExternalSessionStore(null).Get<string>("key"));

            new MvcExternalSessionStore(http).Set("key", null);
            Assert.Null(new MvcExternalSessionStore(http).Get<string>("key"));
        }

        [Fact]
        public void 外部系統的物件取回後是同一個執行個體且登出仍保留()
        {
            var http = FakeHttp.Create().SignIn();
            var cookies = new System.Net.CookieContainer();
            new MvcExternalSessionStore(http).Set("cookies", cookies);

            new MvcCurrentUser(http).SignOut();

            Assert.Same(cookies, new MvcExternalSessionStore(http).Get<System.Net.CookieContainer>("cookies"));
            Assert.Null(new MvcExternalSessionStore(http).Get<List<string>>("cookies"));
        }

        [Fact]
        public void 沒有Session時寫入不保留()
        {
            var store = new MvcExternalSessionStore(null);
            store.Set("key", "value");
            Assert.Null(store.Get<string>("key"));
        }

        [Fact]
        public void 來源位址優先使用轉送清單第一筆()
        {
            var request = FakeHttp.Create().Request;
            request.HttpContext.Connection.RemoteIpAddress = IPAddress.Parse("10.0.0.1");
            Assert.Equal("10.0.0.1", request.GetClientIpAddress());

            request.Headers["X-Forwarded-For"] = "192.0.2.1, 10.0.0.2";
            Assert.Equal("192.0.2.1", request.GetClientIpAddress());
        }

        private static bool Allowed(IAuthorizationFilter filter, HttpContext http) => Run(filter, http).Result == null;

        /// <summary>執行篩選器。預設使用需登入的 Action，指定名稱時使用 AccountController 的 Action。</summary>
        private static AuthorizationFilterContext Run(IAuthorizationFilter filter, HttpContext http, string action = null)
        {
            var controller = action == null ? typeof(SearchCargoController) : typeof(AccountController);
            var method = controller.GetMethod(action ?? nameof(SearchCargoController.Index));
            var descriptor = new ControllerActionDescriptor
            {
                MethodInfo = method, ControllerTypeInfo = controller.GetTypeInfo()
            };
            var context = new AuthorizationFilterContext(new ActionContext(http, EmptyController.Context(http).RouteData, descriptor), new List<IFilterMetadata>());
            filter.OnAuthorization(context);
            return context;
        }
    }
}
