using Service.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Service.Tests.Extensions
{
    /// <summary>代碼對照表要和資料庫一樣，不分大小寫並忽略尾端空白。</summary>
    public sealed class DatabaseTextComparerTests
    {
        [Theory]
        [InlineData("C001", "c001", true)]
        [InlineData("C001", "C001  ", true)]
        [InlineData("C001", " C001", false)]
        [InlineData("C001", "C002", false)]
        [InlineData(null, null, true)]
        [InlineData(null, "", false)]
        public void 比較方式與資料庫相同(string left, string right, bool expected)
        {
            Assert.Equal(expected, DatabaseTextComparer.Instance.Equals(left, right));
            if (expected) Assert.Equal(DatabaseTextComparer.Instance.GetHashCode(left), DatabaseTextComparer.Instance.GetHashCode(right));
        }

        [Fact]
        public void 相同代碼只留一筆並可轉成不分大小寫的對照表()
        {
            var names = new[] { "C001", "c001", "C001 ", "C002" }
                .GroupBy(code => code, DatabaseTextComparer.Instance)
                .ToDictionary(group => group.Key, group => group.Count(), DatabaseTextComparer.Instance);

            Assert.Equal(3, names["c001 "]);
            Assert.Equal(2, new Dictionary<string, int>(names, StringComparer.OrdinalIgnoreCase).Count);
        }
    }
}
