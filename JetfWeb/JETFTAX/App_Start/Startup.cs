using JETFTAX.Infrastructure;
using Hangfire;
using Microsoft.Owin;
using Owin;

[assembly: OwinStartup(typeof(JETFTAX.App_Start.Startup))]
namespace JETFTAX.App_Start
{
    public class Startup
    {
        public void Configuration(IAppBuilder app)
        {
            app.MapSignalR();

#if DEBUG
            GlobalConfiguration.Configuration.UseInMemoryStorage();
#else
            GlobalConfiguration.Configuration
                .UseSqlServerStorage(JetfSettings.HangfireConnection);
#endif

#if !DEBUG
            app.UseHangfireDashboard("/hangfire");
            app.UseHangfireServer();

            // 設定排程任務
            HangfireJobs.Register(new RecurringJobManager());
#endif
        }
    }
}
