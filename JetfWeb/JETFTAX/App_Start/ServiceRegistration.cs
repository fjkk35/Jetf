using Autofac;
using CompanyRegistrationLibrary;
using JETFTAX.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Service.Data;
using Service.Files;
using Service.Models.AiAssistant;
using Service.Models.SystemLog;
using Service.Services;
using Service.Services.AiAssistant;
using Service.Services.CptTradeVan;
using Service.Services.Job.SjlWarehouseNoticeJob.Domain;
using Service.Services.SeaShenzhenOriginal;
using System;
using System.IO;
using TelegramLibrary;

namespace JETFTAX
{
    /// <summary>資料庫、檔案、外部連線與商業邏輯服務的註冊。與網站要求有關的註冊放在 DependencyConfig。</summary>
    internal static class ServiceRegistration
    {
        /// <summary>註冊全部服務；root 為網站的實體根目錄。</summary>
        public static void Register(ContainerBuilder builder, string root)
        {
            RegisterDatabase(builder);
            RegisterFiles(builder, root);
            RegisterServices(builder);
            builder.RegisterInstance(new SystemLogOptions { Directory = Program.LogDirectory, MenuFile = Path.Combine(root, "Scripts", "_Layout.js") });
            RegisterAiAssistant(builder, root);
        }

        private static void RegisterDatabase(ContainerBuilder builder)
        {
            // 直接使用 ADO.NET 或 Dapper 的服務各自持有連線，避免不同交易互相影響。
            builder.Register(scope => scope.Resolve<JetfConnectionFactory>().CreateConnection())
                   .InstancePerDependency();
        }

        private static void RegisterFiles(ContainerBuilder builder, string root)
        {
            builder.RegisterInstance(new FileStorageService(
                Path.Combine(root, "UploadFIle"),
                JetfSettings.AttachmentDirectory,
                Path.Combine(root, "Download"),
                Path.Combine(root, "Excel")));
            builder.RegisterInstance(new DownloadFileStore(Path.Combine(root, "ExportTemp")));
        }

        /// <summary>註冊 jetf、DATA_CENTER 的連線設定與 DbContext，以及寫入 jetf 的共用服務，每次網站要求或排程執行各有一份。</summary>
        public static void AddDatabase(IServiceCollection services) => services
            .AddJetfData(JetfSettings.DefaultConnection)
            .AddScoped<SjlWarehouseNoticeService>();

        /// <summary>註冊呼叫外部網站使用的 HTTP 連線。</summary>
        public static void AddHttpClients(IServiceCollection services)
        {
            services.AddHttpClient();
            services.AddHttpClient(nameof(CptPortalApi), client =>
            {
                client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/154.0.0.0 Safari/537.36");
            });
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
                   .InstancePerLifetimeScope();

            // 人工調整與背景排程共用新竹物流用戶端。
            builder.RegisterType<SeaShenzhenHctClient>().SingleInstance();

            builder.RegisterInstance(new SjlWarehouseNoticeOptions { ApiKey = JetfSettings.SjlWarehouseApiKey });

            // 經濟部公司登記查詢，由共用程式庫提供。
            builder.RegisterType<CompanyRegistration>().InstancePerLifetimeScope();

            builder.Register(scope => new TelegramBot(scope.Resolve<JetfConnectionFactory>().CreateConnection))
                   .InstancePerLifetimeScope();
        }

        private static void RegisterAiAssistant(ContainerBuilder builder, string root)
        {
            var options = new AiAssistantOptions
            {
                Model = JetfSettings.AiAssistantModel,
                Effort = JetfSettings.AiAssistantEffort,
                KnowledgeDirectory = Path.Combine(root, "App_Data", "AiKnowledge"),
                // 建議設定只有讀取權限的 AiReadOnlyConnection；未設定時使用主連線，
                // 由 AiSqlQueryValidator 只允許 SELECT，並在交易中執行後一律回滾。
                QueryConnectionString = JetfSettings.AiReadOnlyConnection ?? JetfSettings.DefaultConnection
            };
            builder.RegisterInstance(options);

            // Claude API 用戶端重複使用 HTTP 連線，整個網站共用一個；API 金鑰從 jetf.dbo.AiAssistantConfig 讀取並快取 10 分鐘。
            builder.RegisterType<AiAnthropicClientProvider>().SingleInstance();
        }
    }
}
