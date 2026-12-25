using System;
using System.IO;

namespace Service.Tests.Support
{
    /// <summary>每個測試使用獨立的暫存目錄，結束時移除。</summary>
    internal sealed class TemporaryDirectory : IDisposable
    {
        public TemporaryDirectory()
        {
            Root = Path.Combine(Path.GetTempPath(), $"jetf-tests-{Guid.NewGuid():N}");
            Directory.CreateDirectory(Root);
        }

        public string Root { get; }

        public string Combine(string name) => Path.Combine(Root, name);

        public void Dispose() => Directory.Delete(Root, true);
    }
}
