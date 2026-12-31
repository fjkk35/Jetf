using Hangfire;
using Service.Files;
using Service.Services;
using Service.Services.Job.CainiaoCheckJob;
using Service.Services.Job.CainiaoNeedJob;
using Service.Services.Job.ComponentJob;
using Service.Services.Job.FeeMasterCodJob;
using Service.Services.Job.FtzWebClientJob;
using Service.Services.Job.IncomeJob;
using Service.Services.Job.SeaShenzhenHctJob;
using Service.Services.Job.SeaShenzhenHctTrackingJob;
using Service.Services.Job.SeaTaxCheckJob;
using Service.Services.Job.ShipmentInboundProcessStageTransferJob;
using Service.Services.Job.SjlJob;
using Service.Services.Job.SjlWarehouseNoticeJob;
using Service.Services.Job.TactWebClientJob;
using System;

namespace JETFTAX.App_Start
{
    /// <summary>全部排程的名稱、執行時間與工作。新增或調整排程只改這裡。</summary>
    internal static class HangfireJobs
    {
        /// <summary>登記全部排程；名稱相同的排程會更新成目前的設定。</summary>
        public static void Register(IRecurringJobManager jobs)
        {
            var timeZoneOptions = new RecurringJobOptions
            {
                TimeZone = TimeZoneInfo.FindSystemTimeZoneById("Taipei Standard Time"),
                MisfireHandling = MisfireHandlingMode.Strict
            };

            jobs.AddOrUpdate<DownloadFileStore>("清理下載暫存檔",
                store => store.CleanPreviousDays(), Cron.Daily(3, 0), timeZoneOptions);

            jobs.AddOrUpdate<TaxJobService>("捷利海運稅金",
                  service => service.RunSeaTaxJobAsync(), Cron.Daily(22, 00), timeZoneOptions);

            jobs.AddOrUpdate<SeaTaxCheckJobService>("海快稅金檢核",
                service => service.SendDailyReportAsync(), "50 19 * * 1-5", timeZoneOptions);

            jobs.AddOrUpdate<TaxJobService>("捷利空運稅金",
                 service => service.RunEtlTaxJobAsync(), Cron.Daily(22, 05), timeZoneOptions);

            jobs.AddOrUpdate<CainiaoCheckJobService>("菜鳥資料檢查",
                    service => service.RunCainiaoCheckJobAsync(),
                    "*/10 8-18 * * *", // 每 10 分鐘執行一次 (08:00 ~ 18:50)
                    timeZoneOptions);

            jobs.AddOrUpdate<CainiaoNeedJobService>("菜鳥需預委任發送訊息",
                service => service.RunCainiaoNeedJob(),
                "50 8,11,14,16 * * *",
                timeZoneOptions);

            jobs.AddOrUpdate<ComponentJobService>("酷彭發送訊息",
                  service => service.RunComponentJobAsync(),
                 "*/10 * * * *",
                  timeZoneOptions);

            jobs.AddOrUpdate<FeeMasterCodJobService>("稅金到付款資料",
                service => service.RunFeeMasterCodJobAsync(),
                Cron.Daily(1, 0),
                timeZoneOptions);

            jobs.AddOrUpdate<IncomeJobService>("海運營收轉檔",
                service => service.InsertIncomeReportSea(), Cron.Daily(08, 00),
                timeZoneOptions);

            jobs.AddOrUpdate<IncomeJobService>("空快營收轉檔",
                service => service.InsertIncomeReportAir(), Cron.Daily(08, 30),
                timeZoneOptions);

            jobs.AddOrUpdate<IncomeJobService>("營收報表",
                service => service.RunIncomeJobAsync(),
                "*/10 09-22 * * *", // 每 10 分鐘執行一次 (09:00 ~ 22:00)
                timeZoneOptions);

            jobs.AddOrUpdate<TactWebClientJobService>("華儲查詢",
                service => service.RunTactWebClientJobAsync(),
                 "*/20 * * * *", // 每 20 分鐘執行一次
                timeZoneOptions);

            jobs.AddOrUpdate<FtzWebClientJobService>("遠雄查詢",
                service => service.RunFtzWebClientJobAsync(),
                 "*/20 * * * *", // 每 20 分鐘執行一次
                timeZoneOptions);

            jobs.AddOrUpdate<SjlJobService>("金祥富稅金資料傳送",
                service => service.RunJhfTaxJobAsync(),
                Cron.Daily(22, 10),
                timeZoneOptions);

            jobs.AddOrUpdate<SeaShenzhenHctJobService>("新遞HCT託運資料傳送",
                service => service.RunSeaShenzhenHctJobAsync(),
                "*/10 * * * *",
                timeZoneOptions);

            jobs.AddOrUpdate<SeaShenzhenHctTrackingJobService>("新遞HCT貨況查詢",
                service => service.RunSeaShenzhenHctTrackingJobAsync(),
                "0 6-22/2 * * *", // 每 2 小時執行一次 (06:00 ~ 22:00)
                timeZoneOptions);

            jobs.AddOrUpdate<ShipmentInboundProcessStageTransferJobService>("預先登記處理轉檔",
                service => service.RunShipmentInboundProcessStageTransferJobAsync(),
                "*/10 8-19 * * *",
                timeZoneOptions);

            jobs.AddOrUpdate<SjlWarehouseNoticeJobService>("捷利倉庫通知傳送",
                service => service.RunSjlWarehouseNoticeJobAsync(),
                "*/10 8-21 * * *", // 每 10 分鐘執行一次 (08:00 ~ 21:50)
                timeZoneOptions);
        }
    }
}
