using Service.Tests.Support;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.IO;
using Xunit;

namespace Service.Tests.Sampled
{
    /// <summary>
    /// 以固定範例資料執行服務內的計算、對應、驗證與 Excel 產生方法，並與基準檔比對。
    /// 用來在升級時發現文字、數值、日期與 Excel 內容的差異；業務規則的預期值寫在其他測試類別。
    /// </summary>
    public class SampledBehaviorTests
    {
        public static IEnumerable<object[]> Services() => SampledMethods.ByService.Keys.Select(service => new object[] { service });

        [Theory]
        [MemberData(nameof(Services))]
        public void Output_matches_the_baseline(string service)
        {
            var type = typeof(_BaseService).Assembly.GetType(service) ?? typeof(Service.EnumTax.ShipmentInboundProcessType).Assembly.GetType(service, true);
            Snapshot.Match($"{type.Name}.txt", SampledRun.Describe(type, SampledMethods.ByService[service]), SourceDirectory());
        }

        private static string SourceDirectory([CallerFilePath] string path = null) => Path.GetDirectoryName(path);
    }
}
