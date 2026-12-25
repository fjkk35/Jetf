using Newtonsoft.Json;
using Service.EnumTax;
using Service.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace JETFTAX.Infrastructure
{
    /// <summary>
    /// 從目前要求的 Session 讀取 Jetf 登入資料，讓同一要求內的登入與登出立即生效。
    /// </summary>
    public sealed class MvcCurrentUser : ICurrentUser
    {
        private const string UserIdKey = "user_id";
        private const string UserNameKey = "user_name";
        private const string PartnersKey = "user_partner";
        private const string AuthoritiesKey = "user_auth";
        private readonly HttpContextBase _context;

        public MvcCurrentUser(HttpContextBase context)
        {
            _context = context;
        }

        public string UserId => _context?.Session?[UserIdKey]?.ToString() ?? string.Empty;

        public string UserName => _context?.Session?[UserNameKey]?.ToString() ?? string.Empty;

        public bool IsAuthenticated => !string.IsNullOrWhiteSpace(UserId);

        public IReadOnlyList<string> Partners => ReadList(PartnersKey);

        public IReadOnlyList<string> Authorities => ReadList(AuthoritiesKey);

        public bool HasAuthority(Authority authority)
        {
            return IsAuthenticated && Authorities.Contains(authority.ToString());
        }

        /// <summary>一般登入及 SSO 共用既有的 Session 欄位。Session 只存文字，清單存成 JSON。</summary>
        public void SignIn(string userId, string userName, List<string> partners, List<string> authorities)
        {
            var session = _context.Session;
            session[UserIdKey] = userId;
            session[UserNameKey] = userName;
            session[PartnersKey] = JsonConvert.SerializeObject(partners);
            session[AuthoritiesKey] = JsonConvert.SerializeObject(authorities);
        }

        /// <summary>只移除 Jetf 登入資訊，保留其他功能的 Session。</summary>
        public void SignOut()
        {
            var session = _context.Session;
            session.Remove(UserIdKey);
            session.Remove(UserNameKey);
            session.Remove(PartnersKey);
            session.Remove(AuthoritiesKey);
        }

        private IReadOnlyList<string> ReadList(string key)
        {
            var json = _context?.Session?[key] as string;
            return string.IsNullOrEmpty(json)
                ? Array.Empty<string>()
                : JsonConvert.DeserializeObject<string[]>(json) ?? Array.Empty<string>();
        }
    }
}
