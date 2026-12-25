using Service.Models.AiAssistant;
using Service.Services.AiAssistant;
using Service.Tests.Support;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Xunit;

namespace Service.Tests.AiAssistant
{
    /// <summary>送給 AI 前的個資遮罩、對話整理與可執行的預存程序。不呼叫 Claude API。</summary>
    public sealed class AiConversationTests
    {
        [Fact]
        public void 同一號碼不同寫法使用相同代號並可還原()
        {
            var masker = new AiPersonalDataMasker();

            Assert.Equal("[手機1] 和 [手機1]、[電話1]、[身分證1]", masker.Mask("0900-000-000 和 0900000000、(02)0000-0000、a100000000"));
            Assert.Equal("0900-000-000", masker.Unmask("[手機1]"));
            Assert.Equal("WHERE A='0900000000' AND B='A100000000' AND C='[手機9]'", masker.ResolveForSql("WHERE A='[手機1]' AND B='[身分證1]' AND C='[手機9]'"));
            Assert.Equal("單號 109000000001 與 test@example.com", masker.Mask("單號 109000000001 與 test@example.com"));
        }

        [Fact]
        public void 對話需以使用者提問結尾且不可過長()
        {
            Assert.Equal((0, "請輸入問題。"), History());
            Assert.Equal((0, "請輸入問題。"), History(("user", "問"), ("assistant", "答")));
            Assert.Equal((1, null), History(("assistant", "答"), ("system", "略過"), ("user", " "), ("user", "問")));
            Assert.StartsWith("問題太長", History(("user", new string('長', 100000))).Error);

            var many = Enumerable.Range(0, 200).Select(index => (index % 2 == 0 ? "user" : "assistant", "內容")).Concat(new[] { ("user", "問") }).ToArray();
            Assert.InRange(History(many).Count, 1, 100);
        }

        [Fact]
        public void 只有清單內的預存程序可執行()
        {
            Assert.True(AiReadOnlyProcedures.IsAllowed("usp_getbatchsearchcargo"));
            Assert.True(AiReadOnlyProcedures.ContainsPersonalData("USP_GetBatchSearchCargo"));
            Assert.False(AiReadOnlyProcedures.ContainsPersonalData("USP_GetCargoTargetBagNumber"));
            Assert.False(AiReadOnlyProcedures.IsAllowed("USP_Unknown"));
            Assert.False(AiReadOnlyProcedures.IsAllowed(null));
            Assert.Equal(string.Empty, AiReadOnlyProcedures.Describe(_ => false));
            Assert.StartsWith("- jetf.dbo.USP_GetCargoTargetBagNumber：", AiReadOnlyProcedures.Describe(name => name.EndsWith("BagNumber")));
        }

        private static (int Count, string Error) History(params (string Role, string Content)[] messages)
        {
            var arguments = new object[] { messages.Select(item => new AiChatMessage { Role = item.Role, Content = item.Content }).ToList(), new AiPersonalDataMasker(), null };
            var result = typeof(AiAssistantService).GetMethod("BuildHistory", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, arguments);
            return ((result as ICollection)?.Count ?? 0, (string)arguments[2]);
        }
    }
}
