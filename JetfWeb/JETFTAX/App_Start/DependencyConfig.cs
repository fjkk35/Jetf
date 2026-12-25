using Autofac;
using Autofac.Core.Lifetime;
using Autofac.Integration.Mvc;
using Hangfire;
using JETFTAX.Infrastructure;
using Service.Files;
using Service.Services;
using System;
using System.Web;
using System.Web.Mvc;

namespace JETFTAX
{
    /// <summary>MVC 與 Hangfire 共用一個容器，每次網站要求或排程執行各有獨立作用域。</summary>
    internal static class DependencyConfig
    {
        public static IDisposable Register()
        {
            var container = BuildContainer();
            DependencyResolver.SetResolver(new AutofacDependencyResolver(container));
            GlobalConfiguration.Configuration.UseAutofacActivator(container);
            return container;
        }

        internal static IContainer BuildContainer()
        {
            var builder = new ContainerBuilder();
            builder.RegisterControllers(typeof(MvcApplication).Assembly);
            RegisterSession(builder);
            ServiceRegistration.Register(builder, AppDomain.CurrentDomain.BaseDirectory);
            return builder.Build();
        }

        private static void RegisterSession(ContainerBuilder builder)
        {
            builder.Register(scope => new MvcCurrentUser(GetRequestContext(scope)))
                   .AsSelf()
                   .As<ICurrentUser>()
                   .InstancePerMatchingLifetimeScope(ServiceRegistration.Scopes);

            builder.Register(scope => new MvcExternalSessionStore(GetRequestContext(scope)))
                   .As<IExternalSessionStore>()
                   .InstancePerMatchingLifetimeScope(ServiceRegistration.Scopes);

            builder.Register(scope => new FileDownloadService(
                       scope.Resolve<DownloadFileStore>(),
                       scope.Resolve<ICurrentUser>(),
                       HttpContext.Current?.Session?.SessionID))
                   .InstancePerRequest();
        }

        // 即使執行排程時有環境中的 HttpContext，也不可沿用網站登入者或外部系統的 Session。
        private static HttpContextBase GetRequestContext(IComponentContext scope)
        {
            if (!Equals(scope.Resolve<ILifetimeScope>().Tag, MatchingScopeLifetimeTags.RequestLifetimeScopeTag))
                return null;

            var context = HttpContext.Current;
            return context == null ? null : new HttpContextWrapper(context);
        }
    }
}
