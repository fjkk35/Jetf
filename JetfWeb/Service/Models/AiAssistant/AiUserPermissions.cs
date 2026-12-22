using System;
using System.Collections.Generic;
using System.Linq;

namespace Service.Models.AiAssistant
{
    /// <summary>
    /// 提問帳號的權限，用來決定 AI 助手可以回答哪些功能、查詢哪些資料表。
    /// 判斷方式與左側選單相同：有功能權限，或功能沒有個別權限時有選單群組的權限。
    /// </summary>
    public sealed class AiUserPermissions
    {
        /// <summary>
        /// 不需要權限的功能使用的代碼，登入即可使用。
        /// </summary>
        public const string Everyone = "所有人";

        /// <summary>
        /// 選單群組權限的前綴，例如「群組:Search」。用於沒有個別權限的功能。
        /// </summary>
        public const string PartnerPrefix = "群組:";

        private readonly HashSet<string> _authorities;
        private readonly HashSet<string> _partners;

        /// <summary>
        /// 建立提問帳號的權限。
        /// </summary>
        /// <param name="authorities">帳號的功能權限代碼。</param>
        /// <param name="partners">帳號的選單群組代碼。</param>
        public AiUserPermissions(IEnumerable<string> authorities, IEnumerable<string> partners)
        {
            _authorities = new HashSet<string>(authorities ?? Enumerable.Empty<string>(), StringComparer.OrdinalIgnoreCase);
            _partners = new HashSet<string>(partners ?? Enumerable.Empty<string>(), StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// 判斷帳號是否具有其中任何一個權限；沒有列出權限時視為沒有權限。
        /// </summary>
        /// <param name="codes">權限代碼、「群組:代碼」或「所有人」。</param>
        public bool HasAny(IEnumerable<string> codes)
        {
            return codes != null && codes.Any(Has);
        }

        private bool Has(string code)
        {
            if (string.Equals(code, Everyone, StringComparison.Ordinal))
            {
                return true;
            }

            return code.StartsWith(PartnerPrefix, StringComparison.Ordinal)
                ? _partners.Contains(code.Substring(PartnerPrefix.Length))
                : _authorities.Contains(code);
        }
    }
}
