using Hangfire;
using Hangfire.Common;
using JETFTAX.App_Start;
using JETFTAX.Tests.Support;
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using Xunit;

namespace JETFTAX.Tests
{
    /// <summary>全部排程的名稱、執行時間、時區與執行的方法。只登記到測試用的清單，不會執行排程。</summary>
    public class JobScheduleTests
    {
        [Fact]
        public void 全部排程的時間與工作不變()
        {
            var jobs = new RecordedJobs();

            HangfireJobs.Register(jobs);

            Snapshot.Match("jobs.txt", string.Join("\n", jobs.Lines), ProjectDirectory());
        }

        private static string ProjectDirectory([CallerFilePath] string path = null) => Path.GetDirectoryName(path);

        /// <summary>只記錄登記內容的排程管理員。</summary>
        private sealed class RecordedJobs : IRecurringJobManager
        {
            public List<string> Lines { get; } = new List<string>();

            public void AddOrUpdate(string recurringJobId, Job job, string cronExpression, RecurringJobOptions options)
                => Lines.Add($"{recurringJobId} | {cronExpression} | {options.TimeZone.Id} | {options.MisfireHandling} | {job.Type.Name}.{job.Method.Name}");

            public void Trigger(string recurringJobId) => throw new NotSupportedException();

            public void RemoveIfExists(string recurringJobId) => throw new NotSupportedException();
        }
    }
}
