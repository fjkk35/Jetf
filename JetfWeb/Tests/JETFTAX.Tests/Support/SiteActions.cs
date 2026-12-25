using JETFTAX.Controllers;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace JETFTAX.Tests.Support
{
    /// <summary>網站全部的 Controller 與 Action。</summary>
    internal static class SiteActions
    {
        public static readonly Type[] Controllers = typeof(AccountController).Assembly.GetTypes()
            .Where(type => typeof(ControllerBase).IsAssignableFrom(type) && type.IsPublic && !type.IsAbstract)
            .OrderBy(type => type.Name, StringComparer.Ordinal).ToArray();

        /// <summary>全部有參數的 Action。</summary>
        public static IEnumerable<MethodInfo> WithParameters => Controllers.SelectMany(Of).Where(action => action.GetParameters().Length > 0);

        /// <summary>可由網址呼叫的 Action。</summary>
        public static IEnumerable<MethodInfo> Of(Type controller)
            => controller.GetMethods(BindingFlags.Instance | BindingFlags.Public)
                .Where(method => !method.IsSpecialName && typeof(Controller).IsAssignableFrom(method.DeclaringType) &&
                                 method.DeclaringType != typeof(Controller) && !method.IsDefined(typeof(NonActionAttribute)));
    }
}
