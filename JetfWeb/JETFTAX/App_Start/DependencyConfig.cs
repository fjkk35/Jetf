using Autofac;
using JETFTAX.Extensions;
using JETFTAX.Infrastructure;
using Microsoft.AspNetCore.Http;
using Service.Files;
using Service.Services;

namespace JETFTAX
{
    /// <summary>網站與排程共用一個容器，每次網站要求或排程執行各有獨立作用域。</summary>
    internal static class DependencyConfig
    {
        /// <summary>註冊全部服務；root 為網站的實體根目錄。</summary>
        public static void Register(ContainerBuilder builder, string root)
        {
            RegisterSession(builder);
            ServiceRegistration.Register(builder, root);
        }

        // 執行排程時沒有 HttpContext，因此不會沿用網站登入者或外部系統的 Session。
        private static void RegisterSession(ContainerBuilder builder)
        {
            builder.Register(scope => new MvcCurrentUser(GetHttpContext(scope)))
                   .AsSelf()
                   .As<ICurrentUser>()
                   .InstancePerLifetimeScope();

            builder.Register(scope => new MvcExternalSessionStore(GetHttpContext(scope)))
                   .As<IExternalSessionStore>()
                   .InstancePerLifetimeScope();

            builder.Register(scope => new FileDownloadService(
                       scope.Resolve<DownloadFileStore>(),
                       scope.Resolve<ICurrentUser>(),
                       GetHttpContext(scope).GetSession()?.Id))
                   .InstancePerLifetimeScope();
        }

        private static HttpContext GetHttpContext(IComponentContext scope) => scope.Resolve<IHttpContextAccessor>().HttpContext;
    }
}
