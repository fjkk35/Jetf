using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace Service.Services.SystemLog
{
    /// <summary>寫入紀錄檔前遮蔽密碼、金鑰、簽章與可辨識的個資。</summary>
    public static class LogMasking
    {
        /// <summary>取代密碼與金鑰的文字。</summary>
        public const string Secret = "***";

        private const string PersonalData = "[個資]";

        /// <summary>名稱包含這些字的欄位一律遮蔽。</summary>
        private static readonly string[] SecretWords =
        {
            "password", "passwd", "secret", "token", "apikey", "credential", "authorization", "captcha", "sessionkey"
        };

        /// <summary>名稱完全相同才遮蔽，避免誤判 SignInTime 等欄位。AcctPw、UserPd 是華儲、遠雄的登入密碼。</summary>
        private static readonly string[] SecretNames = { "pwd", "pw", "acctpw", "userpd", "sign", "signature" };

        private static readonly (Regex Pattern, string Replacement)[] TextRules =
        {
            (Rule(@"\b(password|passwd|pwd|user id|uid|api[_-]?key|secret|token|access_token)(\s*[=:]\s*""?)[^;,&\s""}]+"), $"$1$2{Secret}"),
            (Rule(@"\bBearer\s+[\w\-.~+/=]+"), $"Bearer {Secret}"),
            (Rule(@"\bsk-ant-[\w\-]+"), Secret),
            // Telegram 網址包含機器人金鑰。
            (Rule(@"\bbot\d+:[\w\-]+"), $"bot{Secret}"),
            // SQL Server 的截斷錯誤會附上實際內容，可能是姓名或地址。
            (Rule(@"(Truncated value|截斷的?值)(\s*[:：]\s*)'[^']*'?"), $"$1$2{PersonalData}"),
            (Rule(@"(?<![A-Za-z0-9])[A-Za-z][12A-Da-d89]\d{8}(?!\d)"), PersonalData),
            (Rule(@"(?<!\d)09\d{2}[- ]?\d{3}[- ]?\d{3}(?!\d)"), PersonalData),
            (Rule(@"(?<!\d)(\(0\d{1,2}\)\s?|0\d{1,2}-)\d{3,4}-?\d{4}(?!\d)"), PersonalData)
        };

        /// <summary>欄位內容是否為密碼、金鑰、驗證碼或簽章，不可寫入紀錄檔。</summary>
        public static bool IsSecret(string name)
        {
            return !string.IsNullOrEmpty(name) &&
                (SecretNames.Contains(name, StringComparer.OrdinalIgnoreCase) ||
                 SecretWords.Any(word => name.Contains(word, StringComparison.OrdinalIgnoreCase)));
        }

        /// <summary>遮蔽訊息中的密碼、金鑰、身分證字號與電話，並限制長度。姓名與地址無法可靠辨識。</summary>
        public static string MaskText(string text, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;

            // 先截短再比對，避免很長的訊息拖慢寫入；多留一段避免剛好切在號碼中間。
            text = Cut(text.Trim(), maxLength + 100);
            foreach (var (pattern, replacement) in TextRules) text = pattern.Replace(text, replacement);
            return text.Length <= maxLength ? text : $"{Cut(text, maxLength)}…";
        }

        private static string Cut(string text, int length) => text.Length <= length ? text : text.Substring(0, length);

        private static Regex Rule(string pattern) => new Regex(pattern, RegexOptions.Compiled | RegexOptions.IgnoreCase);
    }
}
