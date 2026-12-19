using System.Collections.Generic;

namespace Service.Services
{
    /// <summary>
    /// 目前 Jetf 登入者的唯讀資訊。未登入或在背景排程中時，識別資料與清單皆為空。
    /// </summary>
    public interface ICurrentUser
    {
        /// <summary>使用者帳號。</summary>
        string UserId { get; }

        /// <summary>使用者姓名。</summary>
        string UserName { get; }

        /// <summary>是否有有效的登入帳號。</summary>
        bool IsAuthenticated { get; }

        /// <summary>登入時取得的合作夥伴清單。</summary>
        IReadOnlyList<string> Partners { get; }

        /// <summary>登入時取得的權限清單。</summary>
        IReadOnlyList<string> Authorities { get; }

        /// <summary>判斷登入者是否具有指定權限。</summary>
        bool HasAuthority(EnumTax.Authority authority);
    }
}
