using System;
using System.Collections.Generic;
using System.Linq;

namespace Service.Services
{
    /// <summary>調整會員與權限群組時，操作者只能處理自己擁有的權限；admin 不受限制。</summary>
    internal static class PermissionRules
    {
        private const string AdminUserId = "admin";

        /// <summary>是否為 admin 帳號；資料庫比對帳號時不分大小寫，這裡相同。</summary>
        public static bool IsAdmin(ICurrentUser user)
            => string.Equals(user.UserId?.Trim(), AdminUserId, StringComparison.OrdinalIgnoreCase);

        /// <summary>操作者是否可以看到並調整這個權限。</summary>
        public static bool CanEditAuthority(ICurrentUser user, string authorityId)
            => IsAdmin(user) || (user.Authorities?.Contains(authorityId, StringComparer.OrdinalIgnoreCase) ?? false);

        /// <summary>只保留操作者可以調整的權限，並去除重複。</summary>
        public static List<string> FilterAuthorities(ICurrentUser user, IEnumerable<string> requested)
            => (requested ?? Enumerable.Empty<string>()).Where(id => CanEditAuthority(user, id)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        /// <summary>操作者是否可以看到、調整並分配這個權限群組：群組裡的權限必須全部都有。</summary>
        public static bool CanEditGroup(ICurrentUser user, IEnumerable<string> groupAuthorities)
            => groupAuthorities.All(id => CanEditAuthority(user, id));

        /// <summary>合併會員的權限群組：操作者看不到的群組維持原本的設定，其他依畫面勾選的內容。</summary>
        /// <param name="editableGroups">操作者可以分配的群組。</param>
        /// <param name="existing">會員原本的群組。</param>
        /// <param name="requested">畫面勾選的群組。</param>
        public static List<int> MergeGroups(ICollection<int> editableGroups, IEnumerable<int> existing, IEnumerable<int> requested)
            => existing.Where(id => !editableGroups.Contains(id))
                .Concat((requested ?? Enumerable.Empty<int>()).Where(editableGroups.Contains))
                .Distinct()
                .ToList();
    }
}
