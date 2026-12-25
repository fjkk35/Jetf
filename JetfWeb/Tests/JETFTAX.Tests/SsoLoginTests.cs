using JETFTAX.Controllers;
using JETFTAX.Tests.Support;
using System;
using System.Reflection;
using System.Web.Mvc;
using System.Web.Routing;
using Xunit;

namespace JETFTAX.Tests
{
    /// <summary>SSO 參數、時效與簽章檢查。簽章正確後會查詢資料庫，因此只測到簽章驗證為止。</summary>
    public class SsoLoginTests
    {
        public SsoLoginTests() => TestSettings.Apply();

        [Fact]
        public void 簽章演算法與外部系統一致()
        {
            // 預期值由 openssl dgst -sha256 -hmac 獨立產生。
            var sign = typeof(AccountController).GetMethod("ComputeSsoSign", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { "admin", "1700000000" });
            Assert.Equal("833a43a4416b959d7813825e49218142f84b618b42341b0d87a87ef87b781b43", sign);
        }

        [Theory]
        [InlineData(null, "1", "x", 400, "001", "缺少必要參數")]
        [InlineData("admin", "abc", "x", 400, "002", "Timestamp 格式錯誤")]
        [InlineData("admin", "-1", "x", 400, "002", "Timestamp 格式錯誤")]
        [InlineData("admin", "1700000000", "x", 401, "003", "Timestamp 已過期")]
        public void 拒絕不合法的參數(string userId, string timestamp, string sign, int status, string code, string message)
            => AssertError(userId, timestamp, sign, status, code, message);

        [Fact]
        public void 拒絕錯誤簽章()
            => AssertError("admin", DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(), new string('0', 64), 401, "004", "Sign 驗證失敗");

        private static void AssertError(string userId, string timestamp, string sign, int status, string code, string message)
        {
            var http = new FakeHttpContext();
            var controller = new AccountController(null, null);
            controller.ControllerContext = new ControllerContext(http, new RouteData(), controller);

            controller.SsoLogin(userId, timestamp, sign).ExecuteResult(controller.ControllerContext);

            Assert.Equal(status, http.Response.StatusCode);
            Assert.Equal($"{{\"code\":\"{code}\",\"message\":\"{message}\"}}", http.Output);
        }
    }
}
