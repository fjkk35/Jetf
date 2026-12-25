using Service.EnumTax;
using Service.Tests.Support;
using System;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.IO;
using Xunit;

namespace Service.Tests.Snapshots
{
    /// <summary>
    /// 記錄全部列舉的數值與中文說明。部分程式檔仍是 Big5 編碼，換編譯環境後中文變成亂碼時會在此失敗。
    /// </summary>
    public class EnumSnapshotTests
    {
        [Fact]
        public void 列舉數值與中文說明不變()
        {
            var lines = typeof(DateType).Assembly.GetTypes()
                .Where(type => type.IsEnum && type.IsPublic)
                .OrderBy(type => type.FullName, StringComparer.Ordinal)
                .SelectMany(type => new[] { $"[{type.FullName}]" }.Concat(type.GetFields(BindingFlags.Public | BindingFlags.Static)
                    .OrderBy(field => Convert.ToInt64(field.GetValue(null)))
                    .ThenBy(field => field.Name, StringComparer.Ordinal)
                    .Select(field => $"{field.Name}={Convert.ToInt64(field.GetValue(null))}|{field.GetCustomAttribute<DescriptionAttribute>()?.Description}")));

            Snapshot.Match("enums.txt", string.Join("\n", lines), ProjectDirectory());
        }

        private static string ProjectDirectory([CallerFilePath] string path = null) => Path.GetDirectoryName(Path.GetDirectoryName(path));
    }
}
