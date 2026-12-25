using Autofac;
using Autofac.Core.Lifetime;
using Hangfire;
using JETFTAX.Controllers;
using JETFTAX.Extensions;
using JETFTAX.Tests.Support;
using Service;
using Service.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Web.Mvc;
using System.Web.Routing;
using Xunit;

namespace JETFTAX.Tests
{
    /// <summary>路由、依賴注入，以及全部 Action 的網址、HTTP 方法與權限。</summary>
    public class HostTests
    {
        private static readonly Type[] Controllers = typeof(AccountController).Assembly.GetTypes()
            .Where(type => typeof(IController).IsAssignableFrom(type) && type.IsPublic && !type.IsAbstract)
            .OrderBy(type => type.Name, StringComparer.Ordinal).ToArray();

        [Theory]
        [InlineData("~/", "Account", "Login", null)]
        [InlineData("~/login/sso", "Account", "SsoLogin", null)]
        [InlineData("~/SearchCargo", "SearchCargo", "Login", null)]
        [InlineData("~/SearchCargo/Index/5", "SearchCargo", "Index", "5")]
        public void 網址對應(string path, string controller, string action, string id)
        {
            var values = Routes().GetRouteData(new FakeHttpContext(path)).Values;

            Assert.Equal((controller, action), ((string)values["controller"], (string)values["action"]));
            if (id != null) Assert.Equal(id, values["id"]);
        }

        [Fact]
        public void 產生網址()
        {
            var url = new UrlHelper(new RequestContext(new FakeHttpContext(), new RouteData()), Routes());

            Assert.Equal("/SearchCargo/Index", url.Action("Index", "SearchCargo"));
            Assert.Equal("/SearchCargo/Index/5?name=A", url.Action("Index", "SearchCargo", new { id = 5, name = "A" }));
            Assert.Equal("/login/sso", url.Action("SsoLogin", "Account"));
        }

        [Fact]
        public void 全部Controller都能由容器建立() => ResolveAll(MatchingScopeLifetimeTags.RequestLifetimeScopeTag, Controllers);

        [Fact]
        public void 全部排程服務都能在背景作用域建立()
        {
            var jobs = typeof(_BaseService).Assembly.GetTypes()
                .Where(type => type.Name.EndsWith("JobService", StringComparison.Ordinal) && type.IsClass && !type.IsAbstract)
                .Append(typeof(Service.Files.DownloadFileStore)).ToArray();

            Assert.True(jobs.Length > 10);
            ResolveAll(AutofacJobActivator.LifetimeScopeTag, jobs);
        }

        [Fact]
        public void 全部Action的方法與權限不變()
        {
            var lines = Controllers.SelectMany(controller => controller.GetMethods(BindingFlags.Instance | BindingFlags.Public)
                .Where(method => !method.IsSpecialName && typeof(Controller).IsAssignableFrom(method.DeclaringType) &&
                                 method.DeclaringType != typeof(Controller) && !method.IsDefined(typeof(NonActionAttribute)))
                .Select(method => Describe(controller, method)))
                .OrderBy(line => line, StringComparer.Ordinal);

            Snapshot.Match("actions.txt", string.Join("\n", lines), ProjectDirectory());
        }

        [Fact]
        public void 全部Controller都使用共用基底()
            => Assert.Empty(Controllers.Where(type => !typeof(BaseController).IsAssignableFrom(type)).Select(type => type.Name));

        [Fact]
        public void 選項與下載結果()
        {
            var item = Assert.Single(new[] { new OptionModel { Text = "文字", Value = "值" } }.ToSelectListItems());
            Assert.Equal(("文字", "值"), (item.Text, item.Value));

            var file = new byte[] { 1 }.ExcelDownload("報表.xlsx");
            Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", file.ContentType);
            Assert.Equal("報表.xlsx", file.FileDownloadName);
            Assert.IsType<HttpNotFoundResult>(((Stream)null).DownloadAttachment("a.txt"));
        }

        private static RouteCollection Routes()
        {
            var routes = new RouteCollection();
            RouteConfig.RegisterRoutes(routes);
            return routes;
        }

        private static void ResolveAll(object scopeTag, IEnumerable<Type> types)
        {
            TestSettings.Apply();
            var errors = new List<string>();
            using (var container = DependencyConfig.BuildContainer())
            {
                foreach (var type in types)
                {
                    using (var scope = container.BeginLifetimeScope(scopeTag))
                    {
                        try
                        {
                            scope.Resolve(type);
                        }
                        catch (Exception ex)
                        {
                            errors.Add($"{type.Name}：{ex.GetBaseException().Message}");
                        }
                    }
                }
            }

            Assert.Empty(errors);
        }

        /// <summary>格式為「Controller/Action(參數) [HTTP 方法] 權限」。</summary>
        private static string Describe(Type controller, MethodInfo method)
        {
            var parameters = string.Join(", ", method.GetParameters().Select(parameter => $"{TypeName(parameter.ParameterType)} {parameter.Name}"));
            var verbs = method.GetCustomAttributes<ActionMethodSelectorAttribute>()
                .Select(attribute => attribute.GetType().Name.Replace("Attribute", string.Empty)).OrderBy(name => name, StringComparer.Ordinal).ToList();
            var filters = AuthorizationNames(controller.GetCustomAttributesData()).Concat(AuthorizationNames(method.GetCustomAttributesData())).ToList();
            return $"{controller.Name.Replace("Controller", string.Empty)}/{method.Name}({parameters}) [{(verbs.Count == 0 ? "Any" : string.Join(",", verbs))}] {(filters.Count == 0 ? "僅需登入" : string.Join(" + ", filters))}";
        }

        private static IEnumerable<string> AuthorizationNames(IList<CustomAttributeData> attributes)
        {
            return attributes
                .Where(attribute => typeof(IAuthorizationFilter).IsAssignableFrom(attribute.AttributeType) || attribute.AttributeType == typeof(AllowAnonymousAttribute))
                .Select(attribute =>
                {
                    var roles = attribute.ConstructorArguments
                        .SelectMany(argument => argument.Value is IEnumerable<CustomAttributeTypedArgument> items ? items : new[] { argument })
                        .Select(argument => argument.ArgumentType.IsEnum ? Enum.GetName(argument.ArgumentType, argument.Value) : argument.Value?.ToString());
                    return $"{attribute.AttributeType.Name.Replace("Attribute", string.Empty)}({string.Join("|", roles)})";
                })
                .OrderBy(name => name, StringComparer.Ordinal);
        }

        private static string TypeName(Type type)
        {
            if (type.IsArray) return $"{TypeName(type.GetElementType())}[]";
            return type.IsGenericType
                ? $"{type.Name.Split('`')[0]}<{string.Join(", ", type.GetGenericArguments().Select(TypeName))}>"
                : type.Name;
        }

        private static string ProjectDirectory([CallerFilePath] string path = null) => Path.GetDirectoryName(path);
    }
}
