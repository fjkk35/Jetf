using JETFTAX.Controllers;
using JETFTAX.Tests.Support;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Xunit;

namespace JETFTAX.Tests
{
    /// <summary>頁面、JavaScript 與選單使用的網址都要有對應的 Action，避免打錯名稱時按鈕失效。</summary>
    public class PageUrlTests
    {
        private static readonly Regex RouterCall = new Regex(@"Router\.action\(\s*['""](\w+)['""]\s*,\s*['""](\w+)['""]\s*\)");
        private static readonly Regex MenuUrl = new Regex(@"\burl:\s*'~/(\w+)/(\w+)");

        [Fact]
        public void 頁面呼叫的網址都有對應的Action()
        {
            var files = Directory.EnumerateFiles(Path.Combine(TestSite.Root, "Views"), "*.cshtml", SearchOption.AllDirectories)
                .Concat(new[] { "common", "directives", "dist", "ng-controllers" }.SelectMany(folder => Directory.EnumerateFiles(Path.Combine(TestSite.Root, "Scripts", folder), "*.*", SearchOption.AllDirectories)))
                .Append(Path.Combine(TestSite.Root, "Scripts", "_Layout.js"))
                .Where(file => Regex.IsMatch(file, @"\.(cshtml|js|ts)$"));
            var actions = Actions();
            actions.Add("signalr/main"); // 即時通知的連線位址，不是 Action。

            var urls = files.SelectMany(file => Urls(File.ReadAllText(file)).Select(url => (File: Path.GetFileName(file), Url: url))).ToList();

            Assert.True(urls.Count > 800, $"只找到 {urls.Count} 個網址，請確認搜尋規則。");
            Assert.Empty(urls.Where(item => !actions.Contains(item.Url)).Select(item => $"{item.File}：{item.Url}").Distinct());
        }

        private static IEnumerable<string> Urls(string content)
            => RouterCall.Matches(content).Cast<Match>().Concat(MenuUrl.Matches(content).Cast<Match>())
                .Select(match => $"{match.Groups[1].Value}/{match.Groups[2].Value}");

        private static HashSet<string> Actions()
            => new HashSet<string>(typeof(AccountController).Assembly.GetTypes()
                .Where(type => typeof(BaseController).IsAssignableFrom(type) && !type.IsAbstract)
                .SelectMany(type => type.GetMethods(BindingFlags.Instance | BindingFlags.Public)
                    .Where(method => typeof(ActionResult).IsAssignableFrom(method.ReturnType) || method.ReturnType.IsGenericType)
                    .Select(method => $"{type.Name.Replace("Controller", string.Empty)}/{method.Name}")), StringComparer.OrdinalIgnoreCase);
    }
}
