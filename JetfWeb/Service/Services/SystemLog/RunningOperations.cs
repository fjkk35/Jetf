using NLog;
using Service.Models.SystemLog;
using System;
using System.Collections.Concurrent;
using System.Diagnostics;

namespace Service.Services.SystemLog
{
    /// <summary>執行中的操作與排程。結束時才會寫入紀錄，因此網站停止時要另外記下還沒有完成的項目。</summary>
    public static class RunningOperations
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private static readonly ConcurrentDictionary<SystemLogScope, (Func<SystemLogEntry> Describe, Stopwatch Stopwatch)> Items =
            new ConcurrentDictionary<SystemLogScope, (Func<SystemLogEntry>, Stopwatch)>();

        /// <summary>開始執行。</summary>
        /// <param name="scope">操作或排程。</param>
        /// <param name="describe">網站停止時才呼叫，回傳種類與參數等內容。</param>
        public static void Add(SystemLogScope scope, Func<SystemLogEntry> describe)
        {
            if (scope != null) Items[scope] = (describe, Stopwatch.StartNew());
        }

        /// <summary>執行結束。</summary>
        public static void Remove(SystemLogScope scope) => Items.TryRemove(scope, out _);

        /// <summary>網站停止時，為每個還在執行的項目寫入一筆紀錄。</summary>
        public static void WriteUnfinished()
        {
            foreach (var (scope, item) in Items)
            {
                using (SystemLogWriter.Begin(scope))
                {
                    try
                    {
                        var entry = item.Describe();
                        entry.CostMs = item.Stopwatch.ElapsedMilliseconds;
                        entry.Result = SystemLogResults.Unfinished;
                        entry.Message = "網站停止時仍在執行";
                        SystemLogWriter.Write(entry);
                    }
                    catch (Exception ex)
                    {
                        Logger.Error(ex, "記錄網站停止時仍在執行的項目時發生錯誤");
                    }
                }
            }
        }
    }
}
