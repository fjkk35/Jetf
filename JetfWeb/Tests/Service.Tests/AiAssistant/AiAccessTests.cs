using Service.Models.AiAssistant;
using Service.Services.AiAssistant;
using Service.Tests.Support;
using System;
using System.IO;
using System.Linq;
using System.Text;
using Xunit;

namespace Service.Tests.AiAssistant
{
    /// <summary>AI 助手的 SQL 唯讀限制、個資判斷與知識文件權限。不呼叫 Claude API，也不查詢資料庫。</summary>
    public class AiAccessTests
    {
        private static readonly AiKnowledgeAccess Access = new AiKnowledgeAccess(
            Array.Empty<AiKnowledgeDocument>(), Array.Empty<string>(),
            new[] { "jetf.FEE_MASTER", "DATA_CENTER.SysCust", "jetf.USER_MASTER", "jetf.USP_GetCargoTargetBagNumber", "jetf.USP_GetBatchSearchCargo" });

        [Theory]
        [InlineData("SELECT TAX1 FROM FEE_MASTER")]
        [InlineData("SELECT a.TAX1 FROM [jetf].[dbo].[FEE_MASTER] a JOIN DATA_CENTER.dbo.SysCust c ON c.Id = a.Id")]
        [InlineData("WITH x AS (SELECT TAX1 FROM FEE_MASTER) SELECT TAX1 FROM x")]
        [InlineData("SELECT TAX1 FROM FEE_MASTER WHERE RECPHONE = '1'")]
        [InlineData("EXEC USP_GetCargoTargetBagNumber @BagNumber = 'A'")]
        public void 允許有權限且不含個資的查詢(string sql)
        {
            var result = AiSqlQueryValidator.Validate(sql, Access);
            Assert.Null(result.Error);
            Assert.False(result.ContainsPersonalData);
        }

        [Theory]
        [InlineData("SELECT * FROM FEE_MASTER")]
        [InlineData("SELECT RecPhone AS x FROM FEE_MASTER")]
        [InlineData("WITH x AS (SELECT RECIPIENT AS y FROM FEE_MASTER) SELECT y FROM x")]
        [InlineData("EXEC USP_GetBatchSearchCargo @Upload_Ope = 'A'")]
        public void 辨識輸出含個資的查詢(string sql)
        {
            var result = AiSqlQueryValidator.Validate(sql, Access);
            Assert.Null(result.Error);
            Assert.True(result.ContainsPersonalData);
        }

        [Theory]
        [InlineData("")]
        [InlineData("SELEC 1")]
        [InlineData("DELETE FROM FEE_MASTER")]
        [InlineData("SELECT 1; DROP TABLE FEE_MASTER")]
        [InlineData("SELECT TAX1 INTO NewTable FROM FEE_MASTER")]
        [InlineData("SELECT Id FROM USER_MASTER")]
        [InlineData("SELECT Id FROM OtherTable")]
        [InlineData("SELECT Id FROM master.sys.objects")]
        [InlineData("SELECT Id FROM Server1.jetf.dbo.FEE_MASTER")]
        [InlineData("SELECT * FROM OPENROWSET('a', 'b', 'c')")]
        [InlineData("EXEC sp_executesql N'SELECT 1'")]
        [InlineData("EXEC ('SELECT 1')")]
        [InlineData("SELECT OBJECT_DEFINITION(1)")]
        public void 拒絕寫入跨庫敏感表與未授權資料(string sql) => Assert.NotNull(AiSqlQueryValidator.Validate(sql, Access).Error);

        [Fact]
        public void 知識文件依權限過濾章節與資料表()
        {
            using (var directory = new TemporaryDirectory())
            {
                Write(directory, "開放", "# 開放\n<!-- AI權限\n選單 → 開放功能 | 所有人 | jetf.TableA\n-->\n## 功能概要\n- **摘要**文字\n## 限制章節\n<!-- AI權限：Authority1 -->\n機密內容\n### 下層\n下層機密\n## 結尾\n公開內容");
                Write(directory, "限制", "# 限制\n<!-- AI權限\n選單 → 限制功能 | 群組:Search | jetf.TableB\n-->\n內容");
                Write(directory, "漏標", "# 漏標\n內容");
                var service = new AiKnowledgeBaseService(new AiAssistantOptions { KnowledgeDirectory = directory.Root });

                var access = service.GetAccess(new AiUserPermissions(null, null));

                var document = Assert.Single(access.Documents);
                Assert.Equal(("開放", "摘要文字"), (document.Name, document.Summary));
                Assert.Contains("公開內容", document.Content);
                Assert.DoesNotContain("機密", document.Content);
                Assert.Equal("選單 → 限制功能", Assert.Single(access.DeniedFunctions));
                Assert.True(access.IsObjectAllowed("JETF", "tablea"));
                Assert.False(access.IsObjectAllowed("jetf", "TableB"));
                Assert.Equal(new[] { "開放", "限制" }.OrderBy(name => name),
                    service.GetAccess(new AiUserPermissions(null, new[] { "Search" })).Documents.Select(item => item.Name).OrderBy(name => name));
            }
        }

        private static void Write(TemporaryDirectory directory, string name, string content)
            => File.WriteAllText(directory.Combine($"{name}.md"), content, new UTF8Encoding(true));
    }
}
