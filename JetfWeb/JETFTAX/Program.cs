using Autofac;
using Autofac.Extensions.DependencyInjection;
using Hangfire;
using JETFTAX.App_Start;
using JETFTAX.Hubs;
using JETFTAX.Infrastructure;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Server.IIS;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.WebEncoders;
using NLog.Extensions.Logging;
using Service.Models.SystemLog;
using Service.Services.SystemLog;
using System;
using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Unicode;

namespace JETFTAX
{
    /// <summary>網站啟動設定。</summary>
    public class Program
    {
        /// <summary>
        /// 執行環境由建置組態決定，不受主機環境變數影響：Debug 為開發、Test 為測試站、Release 為正式站。
        /// 各環境的設定檔（appsettings.Development.json、appsettings.Test.json）會覆寫 appsettings.json。
        /// </summary>
        private const string EnvironmentName =
#if DEBUG
            "Development";
#elif TEST
            "Test";
#else
            "Production";
#endif

        /// <summary>紀錄檔的根目錄，和 NLog.config 的 ${basedir}/Log 相同。</summary>
        internal static readonly string LogDirectory = Path.Combine(AppContext.BaseDirectory, "Log");

        private const int MaxRequestBytes = 100 * 1024 * 1024;

        public static void Main(string[] args)
        {
            LogFolderCleaner.Clean(LogDirectory, DateTime.Today);
            using var app = Build(args);
            if (JetfSettings.HangfireEnabled) HangfireJobs.Register(app.Services.GetRequiredService<IRecurringJobManager>());
            app.Lifetime.ApplicationStarted.Register(() => SystemLogWriter.Write(new SystemLogEntry { Type = SystemLogTypes.Site, Message = "網站啟動" }));
            app.Lifetime.ApplicationStopping.Register(() =>
            {
                SystemLogWriter.Write(new SystemLogEntry { Type = SystemLogTypes.Site, Message = "網站停止" });
                RunningOperations.WriteUnfinished();
            });
            app.Run();
        }

        /// <summary>建立網站，尚未開始接收要求。測試也使用同一份設定。</summary>
        internal static WebApplication Build(string[] args, string root = null)
        {
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                Args = args,
                ApplicationName = typeof(Program).Assembly.GetName().Name,
                EnvironmentName = EnvironmentName,
                ContentRootPath = root
            });
            // 外部網站的回應可能使用 Big5 等編碼。
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            JetfSettings.Use(builder.Configuration);

            builder.Host.UseServiceProviderFactory(new AutofacServiceProviderFactory());
            builder.Host.ConfigureContainer<ContainerBuilder>((_, container) => DependencyConfig.Register(container, builder.Environment.ContentRootPath));
            ConfigureLogging(builder.Logging);
            ConfigureServices(builder.Services);

            var app = builder.Build();
            ConfigurePipeline(app);
            return app;
        }

        private static void ConfigureLogging(ILoggingBuilder logging)
        {
            // 框架只記錄警告以上的訊息；未處理的例外由 RequestLogMiddleware 記錄，不重複寫入。
            logging.ClearProviders().AddNLog(new NLogProviderOptions { RemoveLoggerFactoryFilter = false })
                .SetMinimumLevel(LogLevel.Warning)
                .AddFilter("Hangfire", LogLevel.Information)
                // 資料庫錯誤由各服務的 catch 記錄，不重複寫入。
                .AddFilter("Microsoft.EntityFrameworkCore", LogLevel.None)
                .AddFilter("Microsoft.AspNetCore.Diagnostics.ExceptionHandlerMiddleware", LogLevel.None);
        }

        private static void ConfigureServices(IServiceCollection services)
        {
            services.AddHttpContextAccessor();
            services.AddDistributedMemoryCache();
            services.AddSession(options =>
            {
                options.IdleTimeout = TimeSpan.FromMinutes(480);
                // 測試站與正式站可能在同一台主機；名稱相同時會互相登出。
                options.Cookie.Name = $"JETF.Session.{EnvironmentName}";
                options.Cookie.IsEssential = true;
            });
            services.AddSingleton<StaticAssets>();
            services.AddTransient<ScriptRenderer>();
            services.AddTransient<StyleRenderer>();
            services.AddResponseCompression(options =>
            {
                options.EnableForHttps = true;
                // 只壓縮公開的靜態檔，不壓縮含登入資料的回應。
                options.MimeTypes = new[] { "text/javascript", "text/css", "image/svg+xml" };
            });

            services.Configure<IISServerOptions>(options => options.MaxRequestBodySize = MaxRequestBytes);
            services.Configure<KestrelServerOptions>(options => options.Limits.MaxRequestBodySize = MaxRequestBytes);
            services.Configure<FormOptions>(options =>
            {
                options.MultipartBodyLengthLimit = MaxRequestBytes;
                options.ValueLengthLimit = int.MaxValue;
                options.ValueCountLimit = 100_000;
            });

            // 頁面中的中文直接輸出，不轉成 &#x 代碼。
            services.Configure<WebEncoderOptions>(options => options.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));
            services.Configure<MvcViewOptions>(options =>
            {
                options.HtmlHelperOptions.CheckBoxHiddenInputRenderMode = CheckBoxHiddenInputRenderMode.Inline;
                // 頁面沒有使用 jQuery Validation，不需要輸出 data-val 屬性。
                options.HtmlHelperOptions.ClientValidationEnabled = false;
            });
            services.AddControllersWithViews(MvcConfig.Configure)
                .AddControllersAsServices()
                .AddSessionStateTempDataProvider();
            services.AddSingleton<MainHubNotifier>();
            services.AddSignalR().AddJsonProtocol(options => options.PayloadSerializerOptions.PropertyNamingPolicy = null);
            ServiceRegistration.AddDatabase(services);
            ServiceRegistration.AddHttpClients(services);

            if (JetfSettings.HangfireEnabled)
            {
                services.AddHangfire(configuration => configuration.UseSqlServerStorage(JetfSettings.HangfireConnection).UseFilter(new JobLogFilter()));
                services.AddHangfireServer();
            }
        }

        private static void ConfigurePipeline(WebApplication app)
        {
#if !DEBUG
            app.UseExceptionHandler(error => error.Run(context =>
            {
                context.Response.ContentType = "text/html; charset=utf-8";
                return context.Response.WriteAsync("<!DOCTYPE html><html><head><title>錯誤</title></head><body><h1>錯誤。</h1><h2>處理您的要求時發生錯誤。</h2></body></html>");
            }));
#endif
            app.UseStatusCodePages("text/plain; charset=utf-8", "無法開啟網頁（{0}）");
            app.UseResponseCompression();
            foreach (var folder in StaticAssets.Folders)
            {
                app.UseStaticFiles(new StaticFileOptions
                {
                    FileProvider = new PhysicalFileProvider(Path.Combine(app.Environment.ContentRootPath, folder)),
                    RequestPath = $"/{folder}"
                });
            }

            app.MapGet("/favicon.ico", () => Results.File(Path.Combine(app.Environment.ContentRootPath, "favicon.ico"), "image/x-icon"));
            app.UseSession();
            app.UseMiddleware<RequestLogMiddleware>();
            if (JetfSettings.HangfireEnabled) app.UseHangfireDashboard("/hangfire");
            RouteConfig.RegisterRoutes(app);
        }
    }
}
