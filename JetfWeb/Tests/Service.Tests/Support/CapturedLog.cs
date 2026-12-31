using NLog;
using NLog.Config;
using NLog.Layouts;
using NLog.Targets;
using Service.Models.SystemLog;
using Service.Services.SystemLog;
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Service.Tests.Support
{
    /// <summary>收集執行期間寫入的系統紀錄。其他測試可能同時寫入，要用不重複的內容挑出自己的紀錄；使用的測試類別要加上 [Collection(CapturedLog.Collection)]。</summary>
    internal sealed class CapturedLog : IDisposable
    {
        public const string Collection = "NLog";

        private readonly LoggingConfiguration _previous = LogManager.Configuration;
        private readonly MemoryTarget _target;

        public CapturedLog()
        {
            LogManager.Setup().SetupExtensions(extensions => extensions.RegisterLayoutRenderer<SystemLogLayoutRenderer>("system-log"));
            _target = new MemoryTarget { Layout = new SimpleLayout("${system-log}") };
            var configuration = new LoggingConfiguration();
            configuration.AddRule(LogLevel.Info, LogLevel.Fatal, _target);
            LogManager.Configuration = configuration;
        }

        /// <summary>包含指定內容的紀錄。</summary>
        public List<SystemLogEntry> Find(string marker) => _target.Logs.ToArray().Where(line => line.Contains(marker)).Select(SystemLogWriter.FromJson).ToList();

        public void Dispose() => LogManager.Configuration = _previous;
    }

    /// <summary>會替換 NLog 設定的測試依序執行。</summary>
    [CollectionDefinition(CapturedLog.Collection)]
    public sealed class CapturedLogCollection
    {
    }
}
