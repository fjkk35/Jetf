using JETFTAX.Extensions;
using JETFTAX.Infrastructure;
using NLog;
using System;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Optimization;
using System.Web.Routing;
using System.Web.SessionState;

namespace JETFTAX
{
    public class MvcApplication : System.Web.HttpApplication
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();
        private static IDisposable _dependencies;

        protected void Application_Start()
        {
            LogFolderCleaner.Clean(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Log"), DateTime.Today);

            AreaRegistration.RegisterAllAreas();
            FilterConfig.RegisterGlobalFilters(GlobalFilters.Filters);
            RouteConfig.RegisterRoutes(RouteTable.Routes);
            BundleConfig.RegisterBundles(BundleTable.Bundles);

            //調整Json太長序列化錯誤
            var jsonValueProviderFactory = ValueProviderFactories.Factories
                .OfType<JsonValueProviderFactory>()
                .FirstOrDefault();

            if (jsonValueProviderFactory != null)
            {
                ValueProviderFactories.Factories.Remove(jsonValueProviderFactory);
            }

            ValueProviderFactories.Factories.Add(new CustomJsonValueProviderFactory());

            _dependencies = DependencyConfig.Register();
        }

        protected void Application_End()
        {
            _dependencies?.Dispose();
        }

        protected void Application_AcquireRequestState()
        {
            SetUserIdLogContext();
        }

        protected void Application_EndRequest()
        {
            MappedDiagnosticsLogicalContext.Remove("userId");
        }

        protected void Application_Error()
        {
            var exception = Server.GetLastError();
            if (exception == null)
            {
                return;
            }

            SetUserIdLogContext();

            var request = Context?.Request;
            var method = request?.HttpMethod ?? "UNKNOWN";
            var path = request?.Url?.AbsolutePath ?? request?.RawUrl ?? string.Empty;

            Logger.Error(exception, $"Unhandled_Exception[Error] - [{method}] {path}");
        }

        private void SetUserIdLogContext()
        {
            var hasSessionState = Context?.Handler is IRequiresSessionState || Context?.Handler is IReadOnlySessionState;
            var context = hasSessionState ? new HttpContextWrapper(Context) : null;
            MappedDiagnosticsLogicalContext.Set("userId", context.GetLogUserId());
        }
    }
}
