using Service.Files;
using Autofac;
using Autofac.Core.Lifetime;
using Autofac.Extensions.DependencyInjection;
using Autofac.Integration.Mvc;
using Hangfire;
using JETFTAX.Extensions;
using JETFTAX.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using NLog;
using Service.Data;
using Service.Services;
using Service.Services.CptTradeVan;
using Service.Services.Job.CainiaoCheckJob;
using Service.Services.Job.CainiaoNeedJob;
using Service.Services.Job.ComponentJob;
using Service.Services.Job.FeeMasterCodJob;
using Service.Services.Job.FtzWebClientJob;
using Service.Services.Job.IncomeJob;
using Service.Services.Job.SeaTaxCheckJob;
using Service.Services.Job.SeaShenzhenHctJob;
using Service.Services.Job.ShipmentInboundProcessStageTransferJob;
using Service.Services.Job.SjlJob;
using Service.Services.Job.TactWebClientJob;
using Service.Services.SeaShenzhenOriginal;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Optimization;
using System.Web.Routing;
using System.Web.SessionState;
using TelegramLibrary;

namespace JETFTAX
{
    public class MvcApplication : System.Web.HttpApplication
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        protected void Application_Start()
        {
            CleanupExpiredLogFolders();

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

            var services = new ServiceCollection();
            ConfigureServices(services);
            var resolver = new DotnetCoreDIDependencyResolver(services.BuildServiceProvider());
            DependencyResolver.SetResolver(resolver);

            // 创建Autofac容器构建器
            var builder = new ContainerBuilder();
            builder.Populate(services);
            
            // 自動註冊所有服務
            RegisterAllServices(builder);

            // 構建容器
            var container = builder.Build();
            // 設定MVC的依賴解析器
            DependencyResolver.SetResolver(new AutofacDependencyResolver(container));

            // 設定 Hangfire 使用 Autofac
            GlobalConfiguration.Configuration.UseAutofacActivator(container);
        }

        /// <summary>
        /// 註冊網站與排程所需的服務，讓人工調整與背景排程共用同一個新竹物流用戶端。
        /// </summary>
        private void RegisterAllServices(ContainerBuilder builder)
        {
            var requestScopeTag = MatchingScopeLifetimeTags.RequestLifetimeScopeTag;
            var backgroundJobScopeTag = AutofacJobActivator.LifetimeScopeTag;

            builder.Register(scope => new MvcCurrentUser(GetRequestContext(scope)))
                   .AsSelf()
                   .As<ICurrentUser>()
                   .InstancePerMatchingLifetimeScope(requestScopeTag, backgroundJobScopeTag);

            builder.Register(scope => new MvcExternalSessionStore(GetRequestContext(scope)))
                   .As<IExternalSessionStore>()
                   .InstancePerMatchingLifetimeScope(requestScopeTag, backgroundJobScopeTag);

            var root = AppDomain.CurrentDomain.BaseDirectory;
#if DEBUG
            const string attachmentDirectory = @"F:\UploadProcess";
#else
            const string attachmentDirectory = @"D:\UploadProcess";
#endif
            builder.RegisterInstance(new FileStorageService(
                Path.Combine(root, "UploadFIle"), attachmentDirectory, Path.Combine(root, "Download")));
            builder.RegisterInstance(new DownloadFileStore(Path.Combine(root, "ExportTemp")));
            builder.Register(scope => new FileDownloadService(
                       scope.Resolve<DownloadFileStore>(),
                       scope.Resolve<ICurrentUser>(),
                       HttpContext.Current?.Session?.SessionID))
                   .InstancePerRequest();

            builder.RegisterType<JetfDbContext>()
                   .AsSelf()
                   .InstancePerMatchingLifetimeScope(requestScopeTag, backgroundJobScopeTag);

            builder.RegisterType<DataCenterDbContext>()
                   .AsSelf()
                   .InstancePerMatchingLifetimeScope(requestScopeTag, backgroundJobScopeTag);

            builder.Register(context => new SqlConnection(
                       ConfigurationManager.ConnectionStrings["DefaultConnection"].ConnectionString))
                   .AsSelf()
                   .InstancePerMatchingLifetimeScope(requestScopeTag, backgroundJobScopeTag);

            // 取得當前應用程式域的所有組件
            var serviceAssembly = AppDomain.CurrentDomain.GetAssemblies()
                .FirstOrDefault(a => a.GetName().Name == "Service");

            if (serviceAssembly != null)
            {
                // 自動註冊所有以 "Service" 結尾的類別（排除 Job 相關服務）
                builder.RegisterAssemblyTypes(serviceAssembly)
                       .Where(t => t.Name.EndsWith("Service") && 
                                  t.IsClass && 
                                  !t.IsAbstract &&
                                  t.Namespace != null &&
                                  t.Namespace.StartsWith("Service.Services") &&
                                  !t.Namespace.Contains(".Job") && // 排除 Job 服務
                                  t.Name != "TaxJobService") // 排除 TaxJobService
                       .AsSelf()
                       .InstancePerRequest();

                // 自動註冊 API 類別
                builder.RegisterAssemblyTypes(serviceAssembly)
                       .Where(t => t.Name.EndsWith("Api") && 
                                  t.IsClass && 
                                  !t.IsAbstract)
                       .AsSelf()
                       .InstancePerRequest();
            }

            // 代收金額調整與背景排程共用同一個新竹物流用戶端，避免每次傳送都重新建立 HttpClient。
            builder.RegisterType<SeaShenzhenHctClient>().AsSelf().SingleInstance();

            // 排程作業 - 保持原有註冊方式
            builder.RegisterType<SeaTaxCheckJobService>().AsSelf().InstancePerLifetimeScope();
            builder.RegisterType(typeof(TaxJobService)).As<TaxJobService>().InstancePerLifetimeScope();
            builder.RegisterType(typeof(TelegramBot)).As<TelegramBot>().InstancePerLifetimeScope();
            builder.RegisterType<CainiaoCheckJobService>().AsSelf().InstancePerLifetimeScope();
            builder.RegisterType<ComponentJobService>().AsSelf().InstancePerLifetimeScope();
            builder.RegisterType<FeeMasterCodJobService>().AsSelf().InstancePerLifetimeScope();
            builder.RegisterType<IncomeJobService>().AsSelf().InstancePerLifetimeScope();
            builder.RegisterType<CainiaoNeedJobService>().AsSelf().InstancePerLifetimeScope();
            builder.RegisterType<TactWebClientJobService>().AsSelf().InstancePerLifetimeScope();
            builder.RegisterType<FtzWebClientJobService>().AsSelf().InstancePerLifetimeScope();
            builder.RegisterType<SjlJobService>().AsSelf().InstancePerLifetimeScope();
            builder.RegisterType<SeaShenzhenHctJobService>().AsSelf().InstancePerLifetimeScope();
            builder.RegisterType<ShipmentInboundProcessStageTransferJobService>().AsSelf().InstancePerLifetimeScope();
        }

        /// <summary>背景排程不沿用網站要求的登入者或外部系統 Session。</summary>
        private static HttpContextBase GetRequestContext(IComponentContext scope)
        {
            var isJob = Equals(scope.Resolve<ILifetimeScope>().Tag, AutofacJobActivator.LifetimeScopeTag);
            var context = isJob ? null : HttpContext.Current;
            return context == null ? null : new HttpContextWrapper(context);
        }

        private void ConfigureServices(ServiceCollection services)
        {
            var controlles = typeof(MvcApplication).Assembly.GetExportedTypes()
                .Where(t => !t.IsAbstract)
                .Where(t => typeof(IController).IsAssignableFrom(t))
                .Where(t => t.Name.EndsWith("Controller"));

            foreach (var ctrl in controlles)
            {
                services.AddTransient(ctrl);
            }
            services.AddHttpClient();
            services.AddHttpClient(nameof(CptPortalApi), client =>
            {
                client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/154.0.0.0 Safari/537.36");
            });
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

        private static void CleanupExpiredLogFolders()
        {
            var logRootPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Log");
            if (!Directory.Exists(logRootPath))
            {
                return;
            }

            var expiredDate = DateTime.Today.AddDays(-7);
            foreach (var directory in Directory.GetDirectories(logRootPath))
            {
                var directoryName = Path.GetFileName(directory);
                if (!DateTime.TryParseExact(directoryName, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var logDate))
                {
                    continue;
                }

                if (logDate >= expiredDate)
                {
                    continue;
                }

                Directory.Delete(directory, true);
            }
        }
    }

    internal class DotnetCoreDIDependencyResolver : IDependencyResolver
    {
        private IServiceProvider serviceProvider;

        public DotnetCoreDIDependencyResolver(IServiceProvider serviceProvider)
        {
            this.serviceProvider = serviceProvider;
        }

        public object GetService(Type serviceType)
        {
            return this.serviceProvider.GetService(serviceType);
        }

        public IEnumerable<object> GetServices(Type serviceType)
        {
            return this.serviceProvider.GetServices(serviceType);
        }
    }
}
