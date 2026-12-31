using Hangfire.Server;
using Service.Models.SystemLog;
using Service.Services.SystemLog;
using System;
using System.Diagnostics;

namespace JETFTAX.Infrastructure
{
    /// <summary>每次排程執行結束時寫入一筆系統紀錄，包含耗時與結果。</summary>
    internal sealed class JobLogFilter : IServerFilter
    {
        private const string ItemKey = "SystemLog";

        public void OnPerforming(PerformingContext context)
        {
            var scope = new SystemLogScope { Job = GetName(context) };
            RunningOperations.Add(scope, () => new SystemLogEntry { Type = SystemLogTypes.Job });
            context.Items[ItemKey] = (scope, SystemLogWriter.Begin(scope), Stopwatch.StartNew());
        }

        public void OnPerformed(PerformedContext context)
        {
            if (!(context.Items.TryGetValue(ItemKey, out var item) && item is ValueTuple<SystemLogScope, IDisposable, Stopwatch> state)) return;

            var (scope, end, stopwatch) = state;
            RunningOperations.Remove(scope);
            using (end)
            {
                // 排程多半自行攔截例外並寫入紀錄，沒有往外丟時以錯誤筆數判斷。
                var result = context.Exception != null ? SystemLogResults.Error : scope.ErrorCount > 0 ? SystemLogResults.Failed : SystemLogResults.Success;
                SystemLogWriter.Write(new SystemLogEntry
                {
                    Type = SystemLogTypes.Job,
                    CostMs = stopwatch.ElapsedMilliseconds,
                    Result = result,
                    Message = context.Exception?.GetBaseException().Message ?? scope.ErrorText
                });
            }
        }

        /// <summary>定期排程使用登記的中文名稱，其他使用「類別.方法」。</summary>
        private static string GetName(PerformContext context)
        {
            var name = context.GetJobParameter<string>("RecurringJobId");
            var job = context.BackgroundJob.Job;
            return string.IsNullOrEmpty(name) ? $"{job?.Type.Name}.{job?.Method.Name}" : name;
        }
    }
}
