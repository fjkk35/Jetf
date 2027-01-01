using Microsoft.EntityFrameworkCore;
using NLog;
using Service.Data;
using Service.EnumTax;
using Service.Extensions;
using Service.Services.Job.SjlWarehouseNoticeJob.Domain;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;

namespace Service.Services.Job.SjlWarehouseNoticeJob
{
    /// <summary>
    /// 將待傳送的捷利倉庫通知依序送到捷利物流門戶。
    /// 通知在入庫、出庫與取消出庫時由 <see cref="SjlWarehouseNoticeExtensions"/> 寫入。
    /// </summary>
    public class SjlWarehouseNoticeJobService : _BaseService
    {
        /// <summary>排程名稱，用於紀錄檔。</summary>
        private const string JobName = "捷利倉庫通知傳送";

        /// <summary>避免排程同時執行的鎖名稱。</summary>
        private const string LockName = "SjlWarehouseNotice";

        /// <summary>連續幾筆沒有正常回應時結束這次排程。</summary>
        private const int MaxConsecutiveFailures = 3;

        /// <summary>ResultMessage 欄位的長度上限。</summary>
        private const int ResultMessageMaxLength = 500;

        /// <summary>同一筆通知最多傳送幾次，含第一次。每次排程只傳送一次。</summary>
        internal const int MaxSendCount = 5;

        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly SjlWarehouseNoticeApi _api;
        private readonly SjlWarehouseNoticeOptions _options;

        /// <summary>
        /// 初始化捷利倉庫通知排程。
        /// </summary>
        /// <param name="jetfDbContext">jetf 資料庫。</param>
        /// <param name="dataCenterDbContext">DATA_CENTER 資料庫。</param>
        /// <param name="api">捷利倉庫通知 API。</param>
        /// <param name="options">包含 API 金鑰的設定。</param>
        public SjlWarehouseNoticeJobService(JetfDbContext jetfDbContext, DataCenterDbContext dataCenterDbContext,
            SjlWarehouseNoticeApi api, SjlWarehouseNoticeOptions options) : base(jetfDbContext, dataCenterDbContext)
        {
            _api = api;
            _options = options;
        }

        /// <summary>
        /// 執行通知傳送。前一次還沒結束時略過，避免同一筆重複傳送。
        /// </summary>
        public async Task RunSjlWarehouseNoticeJobAsync()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(_options.ApiKey))
                {
                    Logger.Warn("沒有設定捷利的 API 金鑰，倉庫通知沒有傳送");
                    return;
                }

                await JetfDb.TryRunWithAppLockAsync(LockName, SendNoticesAsync);
            }
            catch (Exception ex)
            {
                WriteJobErrorLog(JobName, ex);
            }
        }

        /// <summary>
        /// 先檢查資料是否符合捷利的規定，再依寫入順序逐筆傳送。金鑰無效或連續沒有正常回應時結束，留待下次排程。
        /// </summary>
        private async Task SendNoticesAsync()
        {
            var notices = await JetfDb.SjlWarehouseNotices
                .Where(x => x.Status == SjlWarehouseNoticeStatus.Pending)
                .OrderBy(x => x.Id)
                .ToListAsync();

            foreach (var notice in notices)
            {
                RejectInvalid(notice);
            }

            await JetfDb.SaveChangesAsync();

            // 捷利要求依入庫、出庫、取消出庫的順序接收，前一筆還要重送時，同一貨件後面的通知留待下次。
            var waitingShipmentIds = new HashSet<int>();
            var consecutiveFailures = 0;
            foreach (var notice in notices.Where(x => x.Status == SjlWarehouseNoticeStatus.Pending))
            {
                if (waitingShipmentIds.Contains(notice.ShipmentInboundId))
                {
                    continue;
                }

                try
                {
                    var result = await SendAsync(notice);
                    ApplyResult(notice, result, DateTime.Now);
                    await JetfDb.SaveChangesAsync();
                    if (notice.Status != SjlWarehouseNoticeStatus.Success)
                    {
                        Logger.For(notice.TrackingNo).Warn($"捷利{notice.NoticeType.ToDescription()}沒有傳送成功：{notice.ResultMessage}");
                    }

                    if (result.HttpStatus == (int)HttpStatusCode.Unauthorized)
                    {
                        return;
                    }

                    consecutiveFailures = result.Status == SjlWarehouseNoticeStatus.Pending ? consecutiveFailures + 1 : 0;
                }
                catch (Exception ex)
                {
                    Logger.For(notice.TrackingNo).Error(ex, "傳送捷利倉庫通知時發生錯誤");

                    // 整批共用同一個 DbContext，沒有存成功的結果不可影響下一筆；這一筆下次重送。
                    JetfDb.Entry(notice).State = EntityState.Detached;
                    waitingShipmentIds.Add(notice.ShipmentInboundId);
                    consecutiveFailures++;
                }

                if (notice.Status == SjlWarehouseNoticeStatus.Pending)
                {
                    waitingShipmentIds.Add(notice.ShipmentInboundId);
                }

                if (consecutiveFailures >= MaxConsecutiveFailures)
                {
                    Logger.Warn($"捷利倉庫通知連續 {MaxConsecutiveFailures} 筆沒有正常回應，留待下次排程重送");
                    return;
                }
            }
        }

        /// <summary>
        /// 將不符合捷利規定的通知記為失敗並寫明原因，不傳送。
        /// </summary>
        /// <param name="notice">待傳送的通知。</param>
        internal static void RejectInvalid(SjlWarehouseNoticeEntity notice)
        {
            var error = SjlWarehouseNoticeContent.Validate(notice);
            if (error == null)
            {
                return;
            }

            notice.Status = SjlWarehouseNoticeStatus.Failed;
            notice.HttpStatus = null;
            notice.ResultMessage = error;
            Logger.For(notice.TrackingNo).Warn($"捷利{notice.NoticeType.ToDescription()}資料不符合規定，沒有傳送：{error}");
        }

        /// <summary>
        /// 將傳送結果寫回通知。沒有正常回應時留待下次排程重送，達到傳送上限後改為失敗，不再重送。
        /// </summary>
        /// <param name="notice">已傳送的通知。</param>
        /// <param name="result">傳送結果。</param>
        /// <param name="now">目前時間。</param>
        internal static void ApplyResult(SjlWarehouseNoticeEntity notice, SjlWarehouseNoticeSendResult result, DateTime now)
        {
            notice.SendCount++;
            notice.SentTime = now;
            notice.HttpStatus = result.HttpStatus;
            notice.Status = result.Status;
            notice.ResultMessage = result.Message.Truncate(ResultMessageMaxLength);
            if (result.Status == SjlWarehouseNoticeStatus.Pending && notice.SendCount >= MaxSendCount)
            {
                var suffix = $"（已傳送 {notice.SendCount} 次，不再重送）";
                notice.Status = SjlWarehouseNoticeStatus.Failed;
                notice.ResultMessage = $"{result.Message.Truncate(ResultMessageMaxLength - suffix.Length)}{suffix}";
            }
        }

        /// <summary>
        /// 呼叫捷利 API，無法連線或逾時視為待重送。
        /// </summary>
        /// <param name="notice">要傳送的通知。</param>
        /// <returns>傳送結果。</returns>
        private async Task<SjlWarehouseNoticeSendResult> SendAsync(SjlWarehouseNoticeEntity notice)
        {
            try
            {
                return await _api.SendAsync(notice.NoticeType, SjlWarehouseNoticeContent.ToJson(notice));
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException)
            {
                Logger.For(notice.TrackingNo).Error(ex, "連線捷利倉庫通知 API 時發生錯誤");
                return new SjlWarehouseNoticeSendResult
                {
                    Status = SjlWarehouseNoticeStatus.Pending,
                    Message = ex is TaskCanceledException ? "捷利逾時沒有回應" : "無法連線到捷利"
                };
            }
        }
    }
}
