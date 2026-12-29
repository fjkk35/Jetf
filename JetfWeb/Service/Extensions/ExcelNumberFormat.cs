using NPOI.SS.UserModel;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Service.Extensions
{
    /// <summary>
    /// 判斷 Excel 數值格式。NPOI 2.5.6 的 DateUtil、DataFormatter 與 HSSFCellStyle.GetDataFormatString
    /// 使用全站共用的暫存，多人同時處理 Excel 時會互相影響，因此讀取上傳檔時改用這裡的方法。規則與 NPOI 相同。
    /// </summary>
    internal static class ExcelNumberFormat
    {
        private static readonly Regex ElapsedTime = new Regex(@"^\[([hH]+|[mM]+|[sS]+)\]$", RegexOptions.Compiled);
        private static readonly Regex Locale = new Regex(@"^\[\$\-.*?\]", RegexOptions.Compiled);
        private static readonly Regex Color = new Regex(@"^\[[a-zA-Z]+\]", RegexOptions.Compiled);
        private static readonly Regex QuotedText = new Regex(@"""[^""\\]*(?:\\.[^""\\]*)*""", RegexOptions.Compiled);
        private static readonly Regex DateLetter = new Regex("[yYmMdDhHsS]", RegexOptions.Compiled);
        private static readonly Regex DateOnly = new Regex(@"^[\[\]yYmMdDhHsS\-T/,. :""\\]+0*[ampAMP/]*$", RegexOptions.Compiled);

        /// <summary>可以直接用 .NET 輸出相同結果的數字格式，例如 0、00000000、#,##0、0.00、0.###。</summary>
        private static readonly Regex PlainNumber = new Regex(@"^((#,##)?0+(\.0+)?|0\.#+)$", RegexOptions.Compiled);

        /// <summary>取得儲存格的格式文字，直接從所屬的活頁簿讀取。</summary>
        public static string GetFormat(ICell cell)
            => cell.CellStyle == null ? null : cell.Sheet.Workbook.CreateDataFormat().GetFormat(cell.CellStyle.DataFormat);

        /// <summary>自訂格式是否為日期或時間。</summary>
        public static bool IsDate(string format)
        {
            if (string.IsNullOrEmpty(format)) return false;

            format = RemoveEscapes(format);
            if (ElapsedTime.IsMatch(format)) return true;

            format = Color.Replace(Locale.Replace(format, string.Empty), string.Empty);

            // 分號後是負數、零與文字的格式，只看第一段。
            var separator = format.IndexOf(';');
            if (separator > 0 && separator < format.Length - 1) format = format.Substring(0, separator);

            return DateLetter.IsMatch(format) && DateOnly.IsMatch(QuotedText.Replace(format, string.Empty));
        }

        /// <summary>
        /// 依格式輸出數字。百分比、貨幣等特殊格式，以及一般格式中超過 10 位有效數字的小數回傳 false，由 NPOI 處理。
        /// </summary>
        public static bool TryFormat(double value, string format, out string text)
        {
            if (string.IsNullOrEmpty(format) || format == "General" || format == "@")
            {
                text = value.ToNumberText();
                if (text.Contains('E')) return false;
                return !text.Contains('.') || text.Where(char.IsDigit).SkipWhile(digit => digit == '0').Count() <= 10 && text.Length - text.IndexOf('.') <= 11;
            }

            text = PlainNumber.IsMatch(format) ? value.ToString(format, CultureInfo.InvariantCulture) : null;
            return text != null;
        }

        /// <summary>移除符號前的反斜線與結尾的「;@」。</summary>
        private static string RemoveEscapes(string format)
        {
            var builder = new StringBuilder(format.Length);
            for (var index = 0; index < format.Length; index++)
            {
                var next = index < format.Length - 1 ? format[index + 1] : '\0';
                if (format[index] == '\\' && (next == '-' || next == ',' || next == '.' || next == ' ' || next == '\\')) continue;
                if (format[index] == ';' && next == '@')
                {
                    index++;
                    continue;
                }

                builder.Append(format[index]);
            }

            return builder.ToString();
        }
    }
}
