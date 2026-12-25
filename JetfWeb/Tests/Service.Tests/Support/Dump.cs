using NPOI.SS.UserModel;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text;

namespace Service.Tests.Support
{
    /// <summary>將物件或 Excel 轉成可閱讀、可與基準檔比對的文字。</summary>
    internal static class Dump
    {
        /// <summary>輸出物件內容；清單逐筆輸出，未填的屬性省略。</summary>
        public static string Text(object value) => Describe(value, 0);

        /// <summary>輸出全部工作表的名稱、儲存格值與數值格式；欄寬受字型影響，因此不比對。</summary>
        public static string Workbook(IWorkbook workbook)
        {
            var text = new StringBuilder();
            for (var index = 0; index < workbook.NumberOfSheets; index++)
                text.Append(Sheet(workbook.GetSheetAt(index)));
            return text.ToString();
        }

        /// <summary>輸出單一工作表的內容、合併儲存格與公式。</summary>
        public static string Sheet(ISheet sheet)
        {
            var text = new StringBuilder($"[{sheet.SheetName}]\n");
            for (var rowIndex = 0; rowIndex <= sheet.LastRowNum; rowIndex++)
            {
                var row = sheet.GetRow(rowIndex);
                if (row == null || row.Cells.Count == 0) continue;
                text.Append(rowIndex + 1).Append(": ");
                var last = row.Cells.Where(cell => cell.CellType != CellType.Blank).Select(cell => cell.ColumnIndex).DefaultIfEmpty(-1).Max();
                text.Append(string.Join(" | ", Enumerable.Range(0, last + 1).Select(column => Cell(row.GetCell(column))))).Append('\n');
            }

            var merged = Enumerable.Range(0, sheet.NumMergedRegions).Select(index => sheet.GetMergedRegion(index).FormatAsString()).ToList();
            if (merged.Count > 0) text.Append($"合併: {string.Join(" ", merged.OrderBy(area => area, StringComparer.Ordinal))}\n");
            return text.ToString();
        }

        /// <summary>由檔案內容輸出；ZIP 內的每個 Excel 都會展開。</summary>
        public static string File(byte[] content)
        {
            using (var stream = new MemoryStream(content))
            {
                if (content.Length > 1 && content[0] == 'P' && content[1] == 'K')
                {
                    using (var archive = new ZipArchive(new MemoryStream(content), ZipArchiveMode.Read))
                    {
                        if (archive.GetEntry("[Content_Types].xml") == null)
                            return string.Concat(archive.Entries.Select(entry => $"<{entry.FullName}>\n{File(ReadAll(entry))}"));
                    }
                    return Workbook(WorkbookFactory.Create(stream));
                }
                if (content.Length > 1 && content[0] == 0xD0 && content[1] == 0xCF) return Workbook(WorkbookFactory.Create(stream));
                return $"byte[{content.Length}]";
            }
        }

        private static byte[] ReadAll(ZipArchiveEntry entry)
        {
            using (var source = entry.Open())
            using (var buffer = new MemoryStream())
            {
                source.CopyTo(buffer);
                return buffer.ToArray();
            }
        }

        private static string Cell(ICell cell)
        {
            if (cell == null) return string.Empty;
            var format = cell.CellStyle?.GetDataFormatString();
            var suffix = string.IsNullOrEmpty(format) || format == "General" ? string.Empty : $" {{{format}}}";
            switch (cell.CellType)
            {
                case CellType.Numeric:
                    return DateUtil.IsCellDateFormatted(cell)
                        ? cell.DateCellValue.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + suffix
                        : cell.NumericCellValue.ToString("G15", CultureInfo.InvariantCulture) + suffix;
                case CellType.Formula:
                    return $"={cell.CellFormula}{suffix}";
                case CellType.Boolean:
                    return cell.BooleanCellValue ? "TRUE" : "FALSE";
                case CellType.Blank:
                    return string.Empty;
                default:
                    return $"\"{Escape(cell.ToString())}\"";
            }
        }

        private static string Describe(object value, int depth)
        {
            switch (value)
            {
                case null: return "null";
                case string text: return $"\"{Escape(text)}\"";
                case byte[] content: return File(content);
                case MemoryStream stream: return File(stream.ToArray());
                case IWorkbook workbook: return Workbook(workbook);
                case ISheet sheet: return Sheet(sheet);
                case IRow row: return Sheet(row.Sheet);
                case ICell cell: return Cell(cell);
                case ICellStyle _: return "ICellStyle";
                case DateTime date: return date.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
                case Exception exception: return $"{exception.GetType().Name}: {Escape(exception.Message)}";
                case DataTable table: return $"{string.Join(",", table.Columns.Cast<DataColumn>())}\n{string.Join("\n", table.Rows.Cast<DataRow>().Select(row => string.Join(",", row.ItemArray)))}";
                case Type type: return type.Name;
                case Enum option: return option.ToString();
                case double number: return number.ToString("G15", CultureInfo.InvariantCulture);
                case IFormattable formattable: return formattable.ToString(null, CultureInfo.InvariantCulture);
                case bool flag: return flag ? "true" : "false";
            }

            if (depth > 3) return "...";
            var indent = new string(' ', depth * 2);
            if (value is IDictionary dictionary)
                return Lines(dictionary.Cast<DictionaryEntry>().Select(entry => $"{indent}{Describe(entry.Key, depth + 1)}: {Describe(entry.Value, depth + 1)}"));
            if (value is IEnumerable sequence)
                return Lines(sequence.Cast<object>().Select(item => $"{indent}- {Describe(item, depth + 1)}"));

            return $"{{ {string.Join(", ", Properties(value, depth))} }}";
        }

        private static IEnumerable<string> Properties(object value, int depth)
        {
            foreach (var property in value.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Where(property => property.CanRead && property.GetIndexParameters().Length == 0)
                .OrderBy(property => property.Name, StringComparer.Ordinal))
            {
                var content = property.GetValue(value);
                if (content != null) yield return $"{property.Name}={Describe(content, depth + 1)}";
            }
            foreach (var field in value.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public).OrderBy(field => field.Name, StringComparer.Ordinal))
                yield return $"{field.Name}={Describe(field.GetValue(value), depth + 1)}";
        }

        private static string Lines(IEnumerable<string> items)
        {
            var lines = items.ToList();
            return lines.Count == 0 ? "(空)" : $"\n{string.Join("\n", lines)}";
        }

        private static string Escape(string text) => text.Replace("\r", "\\r").Replace("\n", "\\n").Replace("\u001f", "\\u001f");
    }
}
