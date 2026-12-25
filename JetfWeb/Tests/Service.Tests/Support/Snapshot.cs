using System;
using System.IO;
using System.Text;
using Xunit;

namespace Service.Tests.Support
{
    /// <summary>
    /// 將結果與已確認的基準檔比對。確定要更新基準時，設定環境變數 JETF_UPDATE_SNAPSHOTS=1 執行測試，再檢查 git 差異。
    /// </summary>
    internal static class Snapshot
    {
        public static void Match(string fileName, string actual, string sourceDirectory)
        {
            var path = Path.Combine(sourceDirectory, "Snapshots", fileName);
            if (Environment.GetEnvironmentVariable("JETF_UPDATE_SNAPSHOTS") == "1")
                File.WriteAllText(path, actual.Replace("\n", "\r\n"), new UTF8Encoding(true));

            Assert.True(File.Exists(path), $"找不到基準檔：{path}");
            Assert.Equal(File.ReadAllText(path).Replace("\r\n", "\n"), actual);
        }
    }
}
