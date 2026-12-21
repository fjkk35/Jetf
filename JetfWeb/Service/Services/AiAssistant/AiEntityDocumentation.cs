using NLog;
using Service.Data;
using Service.Models.AiAssistant;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Service.Services.AiAssistant
{
    /// <summary>
    /// 從 Service.xml（編譯時產生的 XML 文件）讀取 EF 實體類別的註解，
    /// 補足資料庫中沒有 MS_Description 的資料表與欄位說明。
    /// </summary>
    public static class AiEntityDocumentation
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();
        private static readonly Lazy<IReadOnlyList<AiEntityTableDocumentation>> Tables =
            new Lazy<IReadOnlyList<AiEntityTableDocumentation>>(Load);

        /// <summary>
        /// 取得所有實體類別對應的資料表說明。
        /// </summary>
        public static IReadOnlyList<AiEntityTableDocumentation> All => Tables.Value;

        /// <summary>
        /// 取得指定資料表的說明；沒有對應的實體類別時回傳 null。
        /// </summary>
        public static AiEntityTableDocumentation Find(string databaseName, string tableName)
        {
            return All.FirstOrDefault(table =>
                string.Equals(table.DatabaseName, databaseName, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(table.TableName, tableName, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// 依欄位名稱找任一資料表的欄位說明（去掉句尾句號），找不到時回傳 null。
        /// 用於把查詢結果的英文欄位名稱換成中文標題。
        /// </summary>
        public static string FindColumnSummary(string columnName)
        {
            if (string.IsNullOrWhiteSpace(columnName))
            {
                return null;
            }

            foreach (var table in All)
            {
                if (table.ColumnSummaries.TryGetValue(columnName, out var summary))
                {
                    return summary.TrimEnd('。', '.');
                }
            }

            return null;
        }

        private static IReadOnlyList<AiEntityTableDocumentation> Load()
        {
            try
            {
                var summaries = LoadXmlSummaries();
                var result = new List<AiEntityTableDocumentation>();
                result.AddRange(DescribeContext(typeof(JetfDbContext), "jetf", summaries));
                result.AddRange(DescribeContext(typeof(DataCenterDbContext), "DATA_CENTER", summaries));
                return result;
            }
            catch (Exception ex)
            {
                // 註解只是輔助資訊，讀不到時 AI 助手仍可使用資料庫結構。
                Logger.Warn(ex, "讀取實體類別註解失敗");
                return new List<AiEntityTableDocumentation>();
            }
        }

        private static IEnumerable<AiEntityTableDocumentation> DescribeContext(
            Type contextType,
            string databaseName,
            IReadOnlyDictionary<string, string> summaries)
        {
            var entityTypes = contextType
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(property => property.PropertyType.IsGenericType &&
                                   property.PropertyType.GetGenericTypeDefinition() == typeof(DbSet<>))
                .Select(property => property.PropertyType.GetGenericArguments()[0])
                .Distinct();

            foreach (var entityType in entityTypes)
            {
                var table = entityType.GetCustomAttribute<TableAttribute>();
                var documentation = new AiEntityTableDocumentation
                {
                    DatabaseName = databaseName,
                    TableName = table?.Name ?? entityType.Name,
                    Summary = GetSummary(summaries, $"T:{entityType.FullName}")
                };

                foreach (var property in entityType.GetProperties(BindingFlags.Public | BindingFlags.Instance))
                {
                    if (property.GetCustomAttribute<NotMappedAttribute>() != null)
                    {
                        continue;
                    }

                    var summary = GetSummary(summaries, $"P:{entityType.FullName}.{property.Name}");
                    if (string.IsNullOrEmpty(summary))
                    {
                        continue;
                    }

                    var columnName = property.GetCustomAttribute<ColumnAttribute>()?.Name ?? property.Name;
                    documentation.ColumnSummaries[columnName] = summary;
                }

                yield return documentation;
            }
        }

        private static string GetSummary(IReadOnlyDictionary<string, string> summaries, string memberName)
        {
            return summaries.TryGetValue(memberName, out var summary) ? summary : null;
        }

        private static IReadOnlyDictionary<string, string> LoadXmlSummaries()
        {
            var result = new Dictionary<string, string>(StringComparer.Ordinal);
            var xmlPath = FindXmlPath();
            if (xmlPath == null)
            {
                Logger.Warn("找不到 Service.xml，AI 助手將無法使用實體類別註解");
                return result;
            }

            var document = XDocument.Load(xmlPath);
            foreach (var member in document.Descendants("member"))
            {
                var name = (string)member.Attribute("name");
                var summary = member.Element("summary");
                if (string.IsNullOrEmpty(name) || summary == null)
                {
                    continue;
                }

                var text = Regex.Replace(summary.Value, @"\s+", " ").Trim();
                if (text.Length > 0)
                {
                    result[name] = text;
                }
            }

            return result;
        }

        private static string FindXmlPath()
        {
            // ASP.NET 會把組件複製到暫存目錄執行，XML 文件要從原始的 bin 目錄找。
            var assembly = typeof(AiEntityDocumentation).Assembly;
            var candidates = new List<string>();
            if (Uri.TryCreate(assembly.CodeBase, UriKind.Absolute, out var codeBase) && codeBase.IsFile)
            {
                candidates.Add(Path.ChangeExtension(codeBase.LocalPath, ".xml"));
            }

            candidates.Add(Path.ChangeExtension(assembly.Location, ".xml"));
            return candidates.FirstOrDefault(File.Exists);
        }
    }
}
