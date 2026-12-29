using Service.Data;
using Service.EnumTax;
using Service.Services.SeaShenzhenOriginal;
using Service.Services.ShipmentInboundRecord;
using Service.Services.ShipmentInboundRecord.Domain;
using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace Service.Services.Job.SeaShenzhenHctTrackingJob
{
    /// <summary>
    /// 查詢新遞託運資料的新竹物流貨況，寫入貨況紀錄與配送狀態，並將已結案的託運原檔標記為不再查詢。
    /// </summary>
    public class SeaShenzhenHctTrackingJobService : _BaseService
    {
        private const string JobName = "新遞 HCT 貨況查詢";
        private const int HctTrackingNoLength = 10;
        private const int MaxConsecutiveQueryFailures = 3;
        private const string ClosedStatusCodePrefix = "C";

        /// <summary>
        /// C 開頭以外也視為結案的貨況代碼：已配達（含缺件、破損、短少）及拒收退回。拒收（H13）後續仍可能退回，不列入。
        /// </summary>
        private static readonly HashSet<string> ClosedStatusCodes = new HashSet<string>(new[]
        {
            HctTrackingStatusCode.H01,
            HctTrackingStatusCode.H02,
            HctTrackingStatusCode.H03,
            HctTrackingStatusCode.H07,
            HctTrackingStatusCode.H08,
            HctTrackingStatusCode.H17
        }.Select(x => x.ToString()), StringComparer.OrdinalIgnoreCase);

        private readonly HctTrackingQueryService _hctTrackingQueryService;

        /// <summary>
        /// 初始化新遞貨況查詢排程。
        /// </summary>
        public SeaShenzhenHctTrackingJobService(JetfDbContext jetfDbContext, DataCenterDbContext dataCenterDbContext,
            HctTrackingQueryService hctTrackingQueryService) : base(jetfDbContext, dataCenterDbContext)
        {
            _hctTrackingQueryService = hctTrackingQueryService;
        }

        /// <summary>
        /// 分批查詢尚未結案的貨號。單批查詢失敗時繼續下一批，連續失敗達上限才結束，留待下次排程處理。
        /// </summary>
        public async Task RunSeaShenzhenHctTrackingJobAsync()
        {
            try
            {
                var openOriginals = await OpenOriginals()
                    .OrderByDescending(x => x.Id)
                    .Select(x => new { x.Id, x.JetfSerial })
                    .ToListAsync();

                var consecutiveFailures = 0;
                for (var i = 0; i < openOriginals.Count; i += HctTrackingQueryService.QueryBatchSize)
                {
                    var batch = openOriginals.Skip(i).Take(HctTrackingQueryService.QueryBatchSize).ToList();

                    Dictionary<string, HctTrackingResult> results;
                    try
                    {
                        results = (await _hctTrackingQueryService.QueryAsync(batch.Select(x => x.JetfSerial)))
                            .ToDictionary(x => x.TrackingNo);
                        consecutiveFailures = 0;
                    }
                    catch (InvalidOperationException ex)
                    {
                        WriteJobErrorLog(JobName, ex);
                        if (++consecutiveFailures >= MaxConsecutiveQueryFailures)
                        {
                            return;
                        }

                        continue;
                    }

                    foreach (var item in batch)
                    {
                        await SaveTrackingAsync(item.Id, results[item.JetfSerial.Trim()]);
                    }
                }
            }
            catch (Exception ex)
            {
                WriteJobErrorLog(JobName, ex);
            }
        }

        /// <summary>
        /// 篩選已成功傳送新竹物流、尚未結案且託運單號為十碼貨號的託運原檔。
        /// </summary>
        private IQueryable<SeaShenzhenOriginalEntity> OpenOriginals()
        {
            return JetfDb.SeaShenzhenOriginals
                .Where(x => x.IsHct && x.IsHctSuccess && !x.IsHctClosed
                    && x.JetfSerial.Trim().Length == HctTrackingNoLength);
        }

        /// <summary>
        /// 儲存單筆貨況，失敗時只記錄錯誤，不影響其他貨號。
        /// 標記結案會改變原檔版本，因此與代收金額調整共用傳送鎖，避免物流已受理的調整無法寫回原檔。
        /// </summary>
        /// <param name="id">託運原檔主鍵。</param>
        /// <param name="result">該貨號的查詢結果，沒有貨況時不處理。</param>
        private async Task SaveTrackingAsync(int id, HctTrackingResult result)
        {
            if (result.Statuses.Count == 0)
            {
                return;
            }

            try
            {
                if (result.Statuses.Any(x => !x.WorkTime.HasValue))
                {
                    throw new FormatException($"貨號 {result.TrackingNo} 的貨況時間格式無法辨識");
                }

                await SeaShenzhenHctSendLock.TryRunAsync(JetfDb, id, () => ApplyTrackingAsync(id, result));
            }
            catch (Exception ex)
            {
                WriteJobErrorLog(JobName, ex);
            }
            finally
            {
                // 整批共用同一個 DbContext，每筆處理後清空追蹤，避免失敗的異動被下一筆一併寫入。
                foreach (var entry in JetfDb.ChangeTracker.Entries().ToList())
                {
                    entry.State = EntityState.Detached;
                }
            }
        }

        /// <summary>
        /// 取得鎖後重新確認原檔仍待查詢，新增未曾寫入的貨況並更新配送狀態。貨況沒有變化時不異動資料。
        /// </summary>
        private async Task ApplyTrackingAsync(int id, HctTrackingResult result)
        {
            var original = await OpenOriginals().SingleOrDefaultAsync(x => x.Id == id);
            if (original == null)
            {
                return;
            }

            var now = DateTime.Now;
            var existing = (await JetfDb.SeaShenzhenHctTrackings.AsNoTracking()
                    .Where(x => x.JetfSerial == result.TrackingNo)
                    .Select(x => new { x.TrackingTime, x.StatusCode, x.Status })
                    .ToListAsync())
                .Select(x => (x.TrackingTime, x.StatusCode, x.Status))
                .ToHashSet();

            foreach (var status in result.Statuses)
            {
                if (existing.Add((status.WorkTime.Value, status.StatusCode, status.Status)))
                {
                    JetfDb.SeaShenzhenHctTrackings.Add(new SeaShenzhenHctTrackingEntity
                    {
                        JetfSerial = result.TrackingNo,
                        TrackingTime = status.WorkTime.Value,
                        Status = status.Status,
                        StatusCode = status.StatusCode,
                        CreatedTime = now
                    });
                }
            }

            // 同一時間有多筆貨況時（例如送達與結案），以新竹物流回傳順序的第一筆為最新。
            var latest = result.Statuses.OrderByDescending(x => x.WorkTime).First();
            var earliestTime = result.Statuses.Min(x => x.WorkTime.Value);

            var delivery = await JetfDb.SeaShenzhenHctDeliveries
                .SingleOrDefaultAsync(x => x.JetfSerial == result.TrackingNo);
            if (delivery == null)
            {
                delivery = new SeaShenzhenHctDeliveryEntity
                {
                    JetfSerial = result.TrackingNo,
                    ShipDate = earliestTime
                };
                JetfDb.SeaShenzhenHctDeliveries.Add(delivery);
            }
            else if (earliestTime < delivery.ShipDate)
            {
                // 新竹物流只保證提供 30 天內的貨況，僅在取得更早的貨況時更新發送日期。
                delivery.ShipDate = earliestTime;
            }

            delivery.DeliveryDate = latest.WorkTime.Value;
            delivery.DeliveryStatus = latest.Status;
            original.IsHctClosed = result.Statuses.Any(x => IsClosed(x.StatusCode));

            if (!JetfDb.ChangeTracker.HasChanges())
            {
                return;
            }

            delivery.UpdatedTime = now;
            await JetfDb.SaveChangesAsync();
        }

        /// <summary>
        /// 判斷貨況代碼是否代表結案：新竹物流「已結案」類別（C 開頭），或列為結案的 H 代碼。
        /// </summary>
        private static bool IsClosed(string statusCode)
        {
            return statusCode != null
                && (statusCode.StartsWith(ClosedStatusCodePrefix, StringComparison.OrdinalIgnoreCase)
                    || ClosedStatusCodes.Contains(statusCode));
        }
    }
}
