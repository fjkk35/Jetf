using Service.EnumTax;
using Service.Services;
using System.Collections.Generic;
using System.Linq;

namespace Service.Tests.Support
{
    /// <summary>固定的測試登入者。</summary>
    internal sealed class FakeCurrentUser : ICurrentUser
    {
        public string UserId => "tester";

        public string UserName => "測試人員";

        public bool IsAuthenticated => true;

        public IReadOnlyList<string> Partners { get; } = new List<string>();

        public IReadOnlyList<string> Authorities { get; } = new List<string>();

        public bool HasAuthority(Authority authority) => Authorities.Contains(authority.ToString());
    }
}
