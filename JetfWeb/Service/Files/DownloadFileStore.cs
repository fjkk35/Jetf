using NLog;
using System;
using System.IO;
using System.Text.RegularExpressions;

namespace Service.Files
{
    /// <summary>
    /// 管理下載專用目錄。網站要求與 Hangfire 使用相同位置，排程不需要登入者資訊。
    /// </summary>
    public sealed class DownloadFileStore
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();
        private static readonly Regex StoredName = new Regex(@"\Ajetf-[A-F0-9]{64}\.download\z");
        private readonly string _directory;

        public DownloadFileStore(string directory)
        {
            _directory = Path.GetFullPath(directory);
        }

        internal void Write(string key, Action<Stream> write)
        {
            Directory.CreateDirectory(_directory);
            var path = Path.Combine(_directory, $"jetf-{key}.download");
            var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            try
            {
                using (stream)
                {
                    write(stream);
                }
            }
            catch
            {
                TryDelete(path);
                throw;
            }
        }

        internal Stream OpenOnce(string key)
        {
            var path = Path.Combine(_directory, $"jetf-{key}.download");
            try
            {
                // MVC 傳送完畢或用戶端中斷連線，關閉串流時由作業系統移除檔案。
                return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None, 81920,
                    FileOptions.SequentialScan | FileOptions.DeleteOnClose);
            }
            catch (FileNotFoundException) { return null; }
            catch (DirectoryNotFoundException) { return null; }
            catch (IOException ex) when ((ex.HResult & 0xffff) == 32) { return null; }
        }

        /// <summary>每天只清理台北時間今天零時之前的下載暫存檔。</summary>
        public void CleanPreviousDays()
        {
            if (!Directory.Exists(_directory)) return;

            var zone = TimeZoneInfo.FindSystemTimeZoneById("Taipei Standard Time");
            var today = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone).Date;
            var cutoffUtc = TimeZoneInfo.ConvertTimeToUtc(today, zone);
            foreach (var path in Directory.EnumerateFiles(_directory, "jetf-*.download"))
            {
                if (!StoredName.IsMatch(Path.GetFileName(path))) continue;
                TryDelete(path, cutoffUtc);
            }
        }

        private static void TryDelete(string path, DateTime? cutoffUtc = null)
        {
            try
            {
                if (!cutoffUtc.HasValue || File.GetLastWriteTimeUtc(path) < cutoffUtc.Value)
                    File.Delete(path);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                Logger.Warn(ex, "無法清除下載暫存檔 {0}", Path.GetFileName(path));
            }
        }
    }
}
