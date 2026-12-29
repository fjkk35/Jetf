using Service.Services;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Service.Tests.Permissions
{
    /// <summary>調整會員群組與群組權限時，只能處理自己擁有的權限。</summary>
    public sealed class PermissionRulesTests
    {
        private static readonly ICurrentUser Staff = new User("staff", "SearchTax", "Cargo");
        private static readonly ICurrentUser Admin = new User("admin");

        [Theory]
        [InlineData("admin", true)]
        [InlineData(" Admin ", true)]
        [InlineData("admin2", false)]
        [InlineData("", false)]
        [InlineData(null, false)]
        public void 判斷admin帳號(string userId, bool expected) => Assert.Equal(expected, PermissionRules.IsAdmin(new User(userId)));

        [Fact]
        public void 只能看到自己擁有的權限()
        {
            Assert.True(PermissionRules.CanEditAuthority(Staff, "SearchTax"));
            Assert.False(PermissionRules.CanEditAuthority(Staff, "UserMaster"));
            Assert.True(PermissionRules.CanEditAuthority(Admin, "UserMaster"));
        }

        [Fact]
        public void 儲存群組時忽略自己沒有的權限()
        {
            Assert.Equal(new[] { "SearchTax", "Cargo" }, PermissionRules.FilterAuthorities(Staff, new[] { "SearchTax", "searchtax", "IncomeReport", "Cargo" }));
            Assert.Equal(new[] { "IncomeReport" }, PermissionRules.FilterAuthorities(Admin, new[] { "IncomeReport" }));
            Assert.Empty(PermissionRules.FilterAuthorities(Staff, null));
        }

        [Theory]
        [InlineData("SearchTax", true)]
        [InlineData("SearchTax,Cargo", true)]
        [InlineData("SearchTax,UserMaster", false)] // 只要有一個權限沒有就看不到
        [InlineData("UserMaster", false)]
        [InlineData("", true)] // 沒有任何權限的群組
        public void 群組的權限全部都有才看得到(string authorities, bool expected)
        {
            var ids = authorities.Split(',').Where(id => id != "").ToArray();

            Assert.Equal(expected, PermissionRules.CanEditGroup(Staff, ids));
            Assert.True(PermissionRules.CanEditGroup(Admin, ids));
        }

        [Theory]
        [InlineData("1,9", "2", "9,2")] // 可以分配 1、2：取消 1、加入 2，看不到的 9 保留
        [InlineData("1,9", "", "9")]
        [InlineData("1", "1,8", "1")] // 夾帶不能分配的群組時忽略
        [InlineData("", "1,1,2", "1,2")]
        [InlineData("1,9", null, "9")]
        public void 儲存會員時保留看不到的群組並忽略不能分配的(string existing, string requested, string expected)
            => Assert.Equal(Ids(expected), PermissionRules.MergeGroups(new[] { 1, 2 }, Ids(existing), requested == null ? null : Ids(requested)));

        private static List<int> Ids(string text) => text.Split(',').Where(id => id != "").Select(int.Parse).ToList();

        private sealed class User : ICurrentUser
        {
            public User(string userId, params string[] authorities)
            {
                UserId = userId;
                Authorities = authorities;
            }

            public string UserId { get; }
            public string UserName => UserId;
            public bool IsAuthenticated => true;
            public IReadOnlyList<string> Partners => new string[0];
            public IReadOnlyList<string> Authorities { get; }
            public bool HasAuthority(EnumTax.Authority authority) => Authorities.Contains(authority.ToString());
        }
    }
}
