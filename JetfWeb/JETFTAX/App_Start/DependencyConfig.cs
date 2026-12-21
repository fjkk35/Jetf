using Autofac;
using Autofac.Core.Lifetime;
using Autofac.Extensions.DependencyInjection;
using Autofac.Integration.Mvc;
using Hangfire;
using JETFTAX.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Service.Data;
using Service.Files;
using Service.Models.AiAssistant;
using Service.Services;
using Service.Services.AiAssistant;
using Service.Services.CptTradeVan;
using Service.Services.SeaShenzhenOriginal;
using System;
using System.IO;
using System.Web;
using System.Web.Mvc;
using TelegramLibrary;

namespace JETFTAX
{
    /// <summary>MVC 與 Hangfire 共用一個容器，每次網站要求或排程執行各有獨立作用域。</summary>
    internal static class DependencyConfig
    {
        private static readonly object[] ServiceScopes =
        {
            MatchingScopeLifetimeTags.RequestLifetimeScopeTag,
            AutofacJobActivator.LifetimeScopeTag
        };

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
            RegisterHttpClients(builder);
            RegisterSession(builder);
            RegisterDatabase(builder);
            RegisterFiles(builder);
            RegisterServices(builder);
            RegisterAiAssistant(builder);
            return builder.Build();
        }

        private static void RegisterAiAssistant(ContainerBuilder builder)
        {
            var options = new AiAssistantOptions
            {
                Model = JetfSettings.AiAssistantModel,
                Effort = JetfSettings.AiAssistantEffort,
                KnowledgeDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "App_Data", "AiKnowledge"),
                // 建議設定只有讀取權限的 AiReadOnlyConnection；未設定時使用主連線，
                // 由 AiSqlQueryValidator 只允許 SELECT，並在交易中執行後一律回滾。
                QueryConnectionString = JetfSettings.AiReadOnlyConnection ?? JetfSettings.DefaultConnection
            };
            builder.RegisterInstance(options);

            // Claude API 用戶端重複使用 HTTP 連線，整個網站共用一個；API 金鑰從 jetf.dbo.AiAssistantConfig 讀取並快取 10 分鐘。
            builder.RegisterType<AiAnthropicClientProvider>().SingleInstance();
        }

        private static void RegisterHttpClients(ContainerBuilder builder)
        {
            // 將 IHttpClientFactory 交由 Autofac 管理，不另外建立 ServiceProvider。
            var services = new ServiceCollection();
            services.AddHttpClient();
            services.AddHttpClient(nameof(CptPortalApi), client =>
            {
                client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/154.0.0.0 Safari/537.36");
            });
            builder.Populate(services);

            // 人工調整與背景排程共用新竹物流用戶端。
            builder.RegisterType<SeaShenzhenHctClient>().SingleInstance();
        }

        private static void RegisterSession(ContainerBuilder builder)
        {
            builder.Register(scope => new MvcCurrentUser(GetRequestContext(scope)))
                   .AsSelf()
                   .As<ICurrentUser>()
                   .InstancePerMatchingLifetimeScope(ServiceScopes);

            builder.Register(scope => new MvcExternalSessionStore(GetRequestContext(scope)))
                   .As<IExternalSessionStore>()
                   .InstancePerMatchingLifetimeScope(ServiceScopes);
        }

        // 即使執行排程時有環境中的 HttpContext，也不可沿用網站登入者或外部系統的 Session。
        private static HttpContextBase GetRequestContext(IComponentContext scope)
        {
            if (!Equals(scope.Resolve<ILifetimeScope>().Tag, MatchingScopeLifetimeTags.RequestLifetimeScopeTag))
                return null;

            var context = HttpContext.Current;
            return context == null ? null : new HttpContextWrapper(context);
        }

        private static void RegisterDatabase(ContainerBuilder builder)
        {
            builder.RegisterInstance(new JetfConnectionFactory(JetfSettings.DefaultConnection));

            builder.RegisterType<JetfDbContext>().InstancePerMatchingLifetimeScope(ServiceScopes);
            builder.RegisterType<DataCenterDbContext>().InstancePerMatchingLifetimeScope(ServiceScopes);

            // 直接使用 ADO.NET 或 Dapper 的服務各自持有連線，避免不同交易互相影響。
            builder.Register(scope => scope.Resolve<JetfConnectionFactory>().CreateConnection())
                   .InstancePerDependency();
        }

        private static void RegisterFiles(ContainerBuilder builder)
        {
            var root = AppDomain.CurrentDomain.BaseDirectory;
            builder.RegisterInstance(new FileStorageService(
                Path.Combine(root, "UploadFIle"),
                JetfSettings.AttachmentDirectory,
                Path.Combine(root, "Download"),
                Path.Combine(root, "Excel")));
            builder.RegisterInstance(new DownloadFileStore(Path.Combine(root, "ExportTemp")));
            builder.Register(scope => new FileDownloadService(
                       scope.Resolve<DownloadFileStore>(),
                       scope.Resolve<ICurrentUser>(),
                       HttpContext.Current?.Session?.SessionID))
                   .InstancePerRequest();
        }

        private static void RegisterServices(ContainerBuilder builder)
        {
            // JobService 也遵循相同的命名規則，不需要逐一重複註冊。
            builder.RegisterAssemblyTypes(typeof(ICurrentUser).Assembly)
                   .Where(type => type.Namespace != null &&
                          (type.Namespace == "Service.Services" ||
                           type.Namespace.StartsWith("Service.Services.", StringComparison.Ordinal)) &&
                          (type.Name.EndsWith("Service", StringComparison.Ordinal) ||
                           type.Name.EndsWith("Api", StringComparison.Ordinal)))
                   .AsSelf()
                   .InstancePerMatchingLifetimeScope(ServiceScopes);

            builder.Register(scope => new TelegramBot(scope.Resolve<JetfConnectionFactory>().CreateConnection))
                   .InstancePerMatchingLifetimeScope(ServiceScopes);
        }
    }
}
