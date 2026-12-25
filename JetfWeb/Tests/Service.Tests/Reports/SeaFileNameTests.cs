using Service.Services.DownloadSeaNew;
using Service.Tests.Support;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Xunit;

namespace Service.Tests.Reports
{
    /// <summary>海快稅金下載檔名。派件與客戶依檔名辨識內容，改動會影響外部作業。</summary>
    public sealed class SeaFileNameTests
    {
        [Fact]
        public void 各倉別與檔案類型的檔名()
        {
            var types = typeof(DownloadSeaNewService).GetNestedType("SeaExportFileType", BindingFlags.NonPublic);
            var lines = from object fileType in Enum.GetValues(types)
                        from taxType in Enum.GetNames(typeof(EnumTax.SeaTaxType)).Concat(new[] { "其他" })
                        select $"{fileType} {taxType}：{Private.Call<string>(typeof(DownloadSeaNewService), "BuildFileName", fileType, taxType, "2026-01-02", 3)}";

            Snapshot.Match("sea-file-names.txt", string.Join("\n", lines), Folder());
        }

        private static string Folder([CallerFilePath] string path = null) => Path.GetDirectoryName(path);
    }
}
