using Service.Models.SystemLog;
using System;
using System.Globalization;
using System.IO;

namespace JETFTAX.Infrastructure
{
    /// <summary>清除過期的 Log 資料夾。</summary>
    internal static class LogFolderCleaner
    {
        /// <summary>刪除名稱為日期（yyyy-MM-dd）且超過保留天數的資料夾，其他資料夾不處理。</summary>
        public static void Clean(string logRootPath, DateTime today)
        {
            if (!Directory.Exists(logRootPath))
            {
                return;
            }

            var expiredDate = today.AddDays(-SystemLogOptions.KeepDays);
            foreach (var directory in Directory.GetDirectories(logRootPath))
            {
                var isDate = DateTime.TryParseExact(Path.GetFileName(directory), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var logDate);
                if (isDate && logDate < expiredDate)
                {
                    Directory.Delete(directory, true);
                }
            }
        }
    }
}
