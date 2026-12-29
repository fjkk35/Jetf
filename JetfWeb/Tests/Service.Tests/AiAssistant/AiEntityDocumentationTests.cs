using Service.Services.AiAssistant;
using Xunit;

namespace Service.Tests.AiAssistant
{
    /// <summary>AI 助手從 JetfData.EFCore.xml 讀取資料表類別的註解；資料表類別或 XML 檔搬移後讀不到時，會在此失敗。</summary>
    public sealed class AiEntityDocumentationTests
    {
        [Theory]
        [InlineData("jetf", "ShipmentInbound", "OutboundDate")]
        [InlineData("DATA_CENTER", "SYS_CUST", "CUST_CODE")]
        public void 讀得到資料表與欄位註解(string database, string table, string column)
        {
            var documentation = AiEntityDocumentation.Find(database, table);

            Assert.NotNull(documentation);
            Assert.False(string.IsNullOrWhiteSpace(documentation.Summary));
            Assert.True(documentation.ColumnSummaries.ContainsKey(column));
        }
    }
}
