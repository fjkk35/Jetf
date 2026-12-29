using System;
using System.Collections.Generic;

namespace Service.Extensions
{
    /// <summary>
    /// 與資料庫相同的文字比較方式：不分大小寫，並忽略尾端空白。
    /// 資料庫查詢條件視為相同的代碼，取回後在程式中分組或對照時也要視為相同。
    /// </summary>
    public sealed class DatabaseTextComparer : IEqualityComparer<string>
    {
        /// <summary>共用的比較器。</summary>
        public static readonly DatabaseTextComparer Instance = new DatabaseTextComparer();

        private DatabaseTextComparer()
        {
        }

        /// <inheritdoc />
        public bool Equals(string x, string y) => string.Equals(x?.TrimEnd(' '), y?.TrimEnd(' '), StringComparison.OrdinalIgnoreCase);

        /// <inheritdoc />
        public int GetHashCode(string value) => value == null ? 0 : StringComparer.OrdinalIgnoreCase.GetHashCode(value.TrimEnd(' '));
    }
}
