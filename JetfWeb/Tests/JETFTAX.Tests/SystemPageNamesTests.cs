using JETFTAX.Tests.Support;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Service.Models.SystemLog;
using Service.Services.SystemLog;
using System;
using System.IO;
using System.Linq;
using Xunit;

namespace JETFTAX.Tests
{
    /// <summary>用網站實際的選單，把紀錄中的路徑換成功能名稱。</summary>
    public class SystemPageNamesTests
    {
        private static SystemPageNames Names() => TestSite.Services.GetRequiredService<SystemLogQueryService>().ReadPageNames();

        [Theory]
        [InlineData("/WorkLoad/SeaBagNoWork", "作業量 → 海快錯單作業")]
        [InlineData("/WorkLoad/SeaBagNoWorkExcel", "作業量 → 海快錯單作業")]
        [InlineData("/workload/seabagnowork", "作業量 → 海快錯單作業")]
        [InlineData("/WorkLoad/EtlBagNoExcel", "作業量 → 上傳空快錯單袋號")]
        [InlineData("/CptTradeVan/Upload", "作業量 → CPT單一入口網站查詢")]
        [InlineData("/CptTradeVan", "作業量 → CPT單一入口網站查詢")]
        [InlineData("/JETFTAX/CptTradeVan/Index/", "作業量 → CPT單一入口網站查詢")]
        [InlineData("/Download/DownloadSeaModifyG", "稅金操作 → 3-5.G類稅金調整明細表")]
        [InlineData("/Download/DownloadSeaModify", "稅金操作 → 3-6.海快TPCT及TIPC稅金調整明細表")]
        [InlineData("/SjlBatchImport/Upload", "捷穩通 → 捷利托運資料上傳")]
        [InlineData("/SjlBatchImport/UpdateTransName", "捷穩通 → 捷利托運資料查詢")]
        [InlineData("/AuthorityGroup/Index", "會員 → 權限群組")]
        [InlineData("/Download/DownloadFile", "下載檔案（多個功能共用）")]
        [InlineData("/Account/Login", "登入")]
        [InlineData("/Step/GetAllSteps", "載入選項或清單（多個功能共用）")]
        [InlineData("/Step/GetAllStepsWithDetails", "海快正式報關 → 步驟管理")]
        [InlineData("/AbnormalState/GetAllAbnormalStates", "海快正式報關 → 海快後段報關系統")]
        [InlineData("/AbnormalState/GetAllAbnormalStatesWithDetails", "海快正式報關 → 異常狀態")]
        [InlineData("/CCLWork/ScanCargoDetailsExcel", "清關作業 → 掃貨上車交接派件公司明細表 或 掃貨上車交接客戶派件公司明細表")]
        [InlineData("/WorkLoad/NotExists", null)]
        [InlineData("/wp-login.php", null)]
        [InlineData("/", null)]
        [InlineData(null, null)]
        public void 路徑換成功能名稱(string path, string expected) => Assert.Equal(expected, Names().Find(path));

        /// <summary>選單改成其他寫法而讀不到時要失敗。</summary>
        [Fact]
        public void 選單的每個頁面都讀得到()
        {
            var pages = File.ReadAllLines(Path.Combine(TestSite.Root, "Scripts", "_Layout.js")).Count(line => !line.TrimStart().StartsWith("//") && line.Contains("url: '~/"));

            Assert.True(pages > 100);
            Assert.Equal(pages, Names().Count);
        }

        /// <summary>新增的 Action 對不到名稱時，補在選單或 SystemPageNames。</summary>
        [Fact]
        public void 每個動作都有功能名稱()
        {
            var names = Names();
            var missing = TestSite.Services.GetRequiredService<IActionDescriptorCollectionProvider>().ActionDescriptors.Items.OfType<ControllerActionDescriptor>()
                .Where(action => action.ControllerTypeInfo.Assembly == typeof(Program).Assembly)
                .Select(action => $"/{action.ControllerName}/{action.ActionName}").Distinct()
                .Where(path => names.Find(path) == null).ToList();

            Assert.Empty(missing);
        }

        /// <summary>寫在程式裡的對照要是網站實際存在的動作，避免改名後失效。</summary>
        [Fact]
        public void 補充對照的動作都存在()
        {
            var actions = TestSite.Services.GetRequiredService<IActionDescriptorCollectionProvider>().ActionDescriptors.Items.OfType<ControllerActionDescriptor>()
                .SelectMany(action => new[] { action.ControllerName, $"{action.ControllerName}/{action.ActionName}" }).ToHashSet(StringComparer.OrdinalIgnoreCase);

            Assert.Empty(SystemPageNames.ExtraKeys.Where(key => !actions.Contains(key)));
        }

        [Fact]
        public void 選單檔不存在時沒有名稱()
        {
            var service = new SystemLogQueryService(new SystemLogOptions { MenuFile = Path.Combine(TestSite.Root, "Scripts", "沒有這個檔案.js") });
            Assert.Null(service.ReadPageNames().Find("/WorkLoad/SeaBagNoWork"));
        }
    }
}
