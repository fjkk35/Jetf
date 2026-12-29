using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Service.Data
{
    /// <summary>
    /// 提供 EF Core 使用 SQL Server 應用程式鎖（sp_getapplock）的擴充方法。
    /// </summary>
    public static class DatabaseAppLockExtensions
    {
        private const int MaxResourceLength = 255;

        /// <summary>
        /// 取得指定資源的排他鎖，鎖屬於目前的交易，交易提交或復原時自動釋放。
        /// 只能擋住使用相同資源名稱取鎖的程式，不會鎖住資料表的資料。
        /// </summary>
        /// <param name="database">已開始交易的資料庫。</param>
        /// <param name="resource">同一資料庫內需互斥的工作應使用相同的資源名稱，區分大小寫，最長 255 個字元。</param>
        /// <param name="timeout">等待其他交易釋放鎖的時間上限，需小於資料庫指令逾時時間。</param>
        /// <returns>取得鎖時回傳 true；等待逾時或無法取得時回傳 false。</returns>
        /// <exception cref="InvalidOperationException">尚未開始交易。</exception>
        public static async Task<bool> TryAcquireAppLockAsync(this DatabaseFacade database, string resource, TimeSpan timeout)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(resource);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(resource.Length, MaxResourceLength, nameof(resource));
            if (database.CurrentTransaction is null)
            {
                throw new InvalidOperationException("取得應用程式鎖前必須先開始交易。");
            }

            var timeoutMilliseconds = (int)timeout.TotalMilliseconds;
            var results = await database.SqlQuery<int>($"""
                DECLARE @result int;
                EXEC @result = sys.sp_getapplock @Resource = {resource}, @LockMode = 'Exclusive',
                    @LockOwner = 'Transaction', @LockTimeout = {timeoutMilliseconds};
                SELECT @result AS Value;
                """).ToListAsync();

            // 0 為立即取得，1 為等待後取得，負數為逾時、取消或死結。
            return results.Single() >= 0;
        }
    }
}
