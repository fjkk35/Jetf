using Microsoft.EntityFrameworkCore;
using System;
using System.Data;
using System.Linq;
using System.Threading.Tasks;

namespace Service.Data
{
    /// <summary>
    /// 提供 EF Core 使用 SQL Server 工作階段應用程式鎖的擴充方法。
    /// </summary>
    public static class EntityFrameworkAppLockExtensions
    {
        /// <summary>
        /// 嘗試立即取得指定資源的排他鎖。取得鎖後執行工作，完成或發生例外時釋放鎖。
        /// </summary>
        /// <param name="context">使用 SQL Server 的資料庫上下文。若連線原本已開啟，結束後會保持開啟。</param>
        /// <param name="resource">同一資料庫內需互斥的工作應使用相同的資源名稱，區分大小寫，最長 255 個字元。</param>
        /// <param name="action">取得鎖後執行的工作。執行期間須保持同一條資料庫連線開啟。</param>
        /// <returns>取得鎖並執行完畢時回傳 true，未取得鎖時略過工作並回傳 false。</returns>
        public static async Task<bool> TryRunWithAppLockAsync(this DbContext context, string resource, Func<Task> action)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            if (string.IsNullOrWhiteSpace(resource) || resource.Length > 255)
            {
                throw new ArgumentException("鎖定資源名稱不可空白或超過 255 個字元。", nameof(resource));
            }

            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            // Session 鎖需在同一條連線取得與釋放，避免 EF 在兩次 SQL 指令之間自動關閉連線。
            var connection = context.Database.GetDbConnection();
            var shouldClose = connection.State == ConnectionState.Closed;
            if (shouldClose)
            {
                await connection.OpenAsync();
            }

            try
            {
                var results = await context.Database.SqlQueryRaw<int>(@"
                    DECLARE @result int;
                    EXEC @result = sys.sp_getapplock @Resource = {0}, @LockMode = 'Exclusive',
                        @LockOwner = 'Session', @LockTimeout = 0;
                    SELECT @result AS Value;", resource).ToListAsync();
                if (results.Single() < 0)
                {
                    return false;
                }

                try
                {
                    await action();
                    return true;
                }
                finally
                {
                    await context.Database.ExecuteSqlRawAsync(
                        "EXEC sys.sp_releaseapplock @Resource = {0}, @LockOwner = 'Session'", resource);
                }
            }
            finally
            {
                if (shouldClose)
                {
                    connection.Close();
                }
            }
        }
    }
}
