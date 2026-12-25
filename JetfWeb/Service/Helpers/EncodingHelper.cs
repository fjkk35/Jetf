using Microsoft.VisualBasic;
using System.Text;

namespace Service.Helpers
{
    /// <summary>
    /// 集中管理需要 Windows 字碼頁的功能。CSV 沒有 BOM 時使用此處的預設編碼，UTF-8 及 UTF-16 的 BOM 由解析器優先辨識。
    /// </summary>
    internal static class EncodingHelper
    {
#if NETCOREAPP
        /// <summary>現代 .NET 需要註冊字碼頁提供者，才能讀取 Big5 及 Windows 系統字碼頁。</summary>
        static EncodingHelper()
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        }
#endif

        /// <summary>大榮 CSV 使用的繁體中文 Windows 字碼頁。</summary>
        public static Encoding Big5 => Encoding.GetEncoding(950);

        /// <summary>TACT 無 BOM 時沿用 Windows 系統字碼頁，與原本 .NET Framework 的預設編碼一致。</summary>
        public static Encoding SystemAnsi => Encoding.GetEncoding(0);

        /// <summary>全形英數字與符號轉為半形。繁體中文的轉換需要 Big5 字碼頁，因此放在此處確保已註冊。</summary>
        public static string ToNarrow(string text) => Strings.StrConv(text ?? string.Empty, VbStrConv.Narrow, 1028);
    }
}
