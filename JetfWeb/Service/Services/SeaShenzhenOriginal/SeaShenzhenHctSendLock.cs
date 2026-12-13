using Service.Data;
using System;
using System.Threading.Tasks;

namespace Service.Services.SeaShenzhenOriginal
{
    /// <summary>
    /// 人工調整和排程依原檔主鍵互斥，避免同時傳送新舊金額。
    /// </summary>
    internal static class SeaShenzhenHctSendLock
    {
        /// <summary>
        /// 以相同的託運原檔鎖名協調人工調整與排程傳送，取得不到鎖時立即略過。
        /// </summary>
        /// <param name="db">提供本次鎖定與傳送作業所需連線的資料庫上下文。</param>
        /// <param name="id">託運原檔主鍵，人工調整與排程以此識別同一筆貨件。</param>
        /// <param name="send">取得鎖後才執行的查詢、傳送及寫入作業。</param>
        /// <returns>取得鎖且作業執行完畢時回傳 true，未取得鎖時回傳 false。物流是否受理須另查傳送結果。</returns>
        public static Task<bool> TryRunAsync(JetfDbContext db, int id, Func<Task> send)
        {
            return db.TryRunWithAppLockAsync($"SeaShenzhenHct:{id}", send);
        }
    }
}
