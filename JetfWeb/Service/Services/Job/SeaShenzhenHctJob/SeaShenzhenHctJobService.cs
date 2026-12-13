using Service.Data;
using Service.Services.SeaShenzhenOriginal;
using System;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Linq;
using System.Threading.Tasks;

namespace Service.Services.Job.SeaShenzhenHctJob
{
    /// <summary>
    /// 將新遞深圳託運資料傳送至 HCT EDI WebService。
    /// </summary>
    public class SeaShenzhenHctJobService : _BaseService
    {
        private const string JobName = "新遞 HCT 託運傳送";
        private const int MaxHctSendCount = 3;
        private readonly SeaShenzhenHctClient _client;

        /// <summary>
        /// 初始化新遞託運資料傳送排程，與人工調整共用新竹物流用戶端。
        /// </summary>
        public SeaShenzhenHctJobService(JetfDbContext jetfDbContext, DataCenterDbContext dataCenterDbContext,
            SeaShenzhenHctClient client) : base(jetfDbContext, dataCenterDbContext)
        {
            _client = client;
        }

        /// <summary>
        /// 只預取待送主鍵。輪到該筆時可能已由人工調整成功，取得鎖後需重新查詢。
        /// </summary>
        public async Task RunSeaShenzhenHctJobAsync()
        {
            try
            {
                var pendingIds = await PendingOriginals().OrderBy(x => x.Id).Select(x => x.Id).ToListAsync();
                foreach (var id in pendingIds)
                {
                    await SeaShenzhenHctSendLock.TryRunAsync(JetfDb, id, () => ProcessOriginalAsync(id));
                }
            }
            catch (Exception ex)
            {
                WriteJobErrorLog(JobName, ex);
            }
        }

        /// <summary>
        /// 篩選由新竹物流配送、尚未傳送成功且排程傳送次數未達上限的託運原檔。
        /// </summary>
        private IQueryable<SeaShenzhenOriginalEntity> PendingOriginals()
        {
            return JetfDb.SeaShenzhenOriginals
                .Where(x => x.IsHct && !x.IsHctSuccess && x.HctSendCount < MaxHctSendCount);
        }

        /// <summary>
        /// 取得傳送鎖後重新確認貨件仍待傳送，再以原檔目前的到付款送交新竹物流。
        /// 若傳送期間原檔已變更，只保留本次傳送紀錄，避免覆蓋新版資料的傳送狀態。
        /// </summary>
        /// <param name="id">本次排程要處理的託運原檔主鍵。</param>
        private async Task ProcessOriginalAsync(int id)
        {
            var original = await PendingOriginals().SingleOrDefaultAsync(x => x.Id == id);
            if (original == null)
            {
                return;
            }

            var log = SeaShenzhenHctClient.CreateLog(original, original.Cc);
            await _client.SendAsync(log);
            JetfDb.SeaShenzhenHctSendLogs.Add(log);
            original.HctSendCount++;
            original.IsHctSuccess = SeaShenzhenHctClient.IsSuccess(log.Success);

            try
            {
                await JetfDb.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                // 傳送期間重新上傳，僅保留舊版的傳送紀錄，新版仍由下次排程處理。
                JetfDb.Entry(original).State = EntityState.Detached;
                await JetfDb.SaveChangesAsync();
            }
        }
    }
}
