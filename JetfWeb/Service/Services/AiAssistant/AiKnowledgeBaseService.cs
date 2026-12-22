using NLog;
using Service.EnumTax;
using Service.Models.AiAssistant;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Service.Services.AiAssistant
{
    /// <summary>
    /// 讀取 AI 助手的知識文件（App_Data/AiKnowledge 下的 Markdown 檔），並依帳號權限過濾。
    /// 權限寫在文件的 HTML 註解中：
    /// 標題下方的「AI權限」區塊每列為「選單群組 → 選單名稱 | 權限代碼 | 資料表」，決定誰可以讀這份文件、可以查哪些資料；
    /// 章節標題下方的「AI權限：代碼」限定該章節（含下層章節）的權限。
    /// 沒有權限區塊的文件一律不開放，避免新文件漏標時外洩。
    /// </summary>
    public class AiKnowledgeBaseService
    {
        private const string FileExtension = ".md";
        private const int SummaryMaxLength = 200;
        private const string PermissionBlockStart = "<!-- AI權限";
        private const string CommentEnd = "-->";
        private const string DeniedSectionText = "（此帳號沒有這項功能的權限，內容不提供。）";

        private static readonly Regex SectionPermissionPattern = new Regex(@"^<!--\s*AI權限\s*[：:](?<codes>.*?)-->$", RegexOptions.Compiled);
        private static readonly Regex HeadingPattern = new Regex(@"^(?<level>#{1,6})\s", RegexOptions.Compiled);
        private static readonly char[] ListSeparators = { '、', ',', '，' };
        private static readonly Logger Logger = LogManager.GetLogger(AiAssistantService.LoggerName);

        private readonly AiAssistantOptions _options;

        /// <summary>
        /// 建立知識文件服務。
        /// </summary>
        /// <param name="options">AI 助手設定。</param>
        public AiKnowledgeBaseService(AiAssistantOptions options)
        {
            _options = options ?? throw new ArgumentNullException(nameof(options));
        }

        /// <summary>
        /// 依帳號權限取得可讀的知識文件與可查詢的資料。
        /// </summary>
        /// <param name="permissions">提問帳號的權限。</param>
        public AiKnowledgeAccess GetAccess(AiUserPermissions permissions)
        {
            if (permissions == null)
            {
                throw new ArgumentNullException(nameof(permissions));
            }

            var documents = new List<AiKnowledgeDocument>();
            var granted = new HashSet<string>(StringComparer.Ordinal);
            var denied = new List<string>();
            var objects = new List<string>();
            foreach (var path in ListFiles())
            {
                var name = Path.GetFileNameWithoutExtension(path);
                var lines = File.ReadAllLines(path, Encoding.UTF8);
                var functions = ReadFunctions(name, lines);
                var allowed = functions.Where(function => permissions.HasAny(function.Codes)).ToList();
                var deniedInDocument = functions.Except(allowed).Select(function => function.MenuName).ToList();
                denied.AddRange(deniedInDocument);
                if (allowed.Count == 0)
                {
                    continue;
                }

                granted.UnionWith(allowed.Select(function => function.MenuName));
                objects.AddRange(allowed.SelectMany(function => function.Objects));
                var content = FilterContent(name, lines, permissions);
                documents.Add(new AiKnowledgeDocument
                {
                    Name = name,
                    Summary = ReadSummary(content),
                    Content = string.Join("\n", content),
                    DeniedFunctions = deniedInDocument
                });
            }

            return new AiKnowledgeAccess(documents, denied.Distinct().Where(name => !granted.Contains(name)).ToList(), objects);
        }

        private IEnumerable<string> ListFiles()
        {
            if (string.IsNullOrWhiteSpace(_options.KnowledgeDirectory) || !Directory.Exists(_options.KnowledgeDirectory))
            {
                return Enumerable.Empty<string>();
            }

            return Directory.GetFiles(_options.KnowledgeDirectory, $"*{FileExtension}")
                .OrderBy(Path.GetFileNameWithoutExtension, StringComparer.Ordinal);
        }

        /// <summary>
        /// 讀取文件開頭的「AI權限」區塊；沒有區塊時回傳空清單，文件不開放給任何人。
        /// </summary>
        private static List<AiFunctionPermission> ReadFunctions(string documentName, string[] lines)
        {
            var functions = new List<AiFunctionPermission>();
            var start = Array.FindIndex(lines, line => line.Trim() == PermissionBlockStart);
            for (var i = start + 1; start >= 0 && i < lines.Length && lines[i].Trim() != CommentEnd; i++)
            {
                var columns = lines[i].Split('|').Select(column => column.Trim()).ToArray();
                if (columns.Length < 2 || columns[0].Length == 0)
                {
                    Logger.Warn($"知識文件「{documentName}」的 AI權限 格式錯誤，已略過：{lines[i]}");
                    continue;
                }

                functions.Add(new AiFunctionPermission
                {
                    MenuName = columns[0],
                    Codes = ParseCodes(documentName, columns[1]),
                    Objects = columns.Length > 2 ? SplitList(columns[2]) : new List<string>()
                });
            }

            if (functions.Count == 0)
            {
                Logger.Warn($"知識文件「{documentName}」沒有 AI權限 區塊，不開放給任何帳號");
            }

            return functions;
        }

        /// <summary>
        /// 移除權限標記與沒有權限的章節。沒有權限的章節保留標題，讓 AI 知道是權限不足。
        /// </summary>
        private static List<string> FilterContent(string documentName, string[] lines, AiUserPermissions permissions)
        {
            var result = new List<string>();
            var inBlock = false;
            var inFence = false;
            var headingLevel = 0;
            var deniedLevel = 0;
            foreach (var line in lines)
            {
                var trimmed = line.Trim();
                if (inBlock)
                {
                    inBlock = trimmed != CommentEnd;
                    continue;
                }

                if (trimmed == PermissionBlockStart)
                {
                    inBlock = true;
                    continue;
                }

                if (trimmed.StartsWith("```", StringComparison.Ordinal))
                {
                    inFence = !inFence;
                }

                // SQL 區塊內的 # 不是標題，例如暫存表。
                var heading = inFence ? Match.Empty : HeadingPattern.Match(line);
                if (heading.Success)
                {
                    headingLevel = heading.Groups["level"].Length;
                    if (deniedLevel > 0 && headingLevel <= deniedLevel)
                    {
                        deniedLevel = 0;
                    }
                }

                if (deniedLevel > 0)
                {
                    continue;
                }

                var section = SectionPermissionPattern.Match(trimmed);
                if (!section.Success)
                {
                    result.Add(line);
                    continue;
                }

                if (!permissions.HasAny(ParseCodes(documentName, section.Groups["codes"].Value)))
                {
                    deniedLevel = Math.Max(headingLevel, 1);
                    result.Add(string.Empty);
                    result.Add(DeniedSectionText);
                    result.Add(string.Empty);
                }
            }

            return result;
        }

        /// <summary>
        /// 解析權限代碼。寫錯的代碼不會符合任何帳號，記錄下來方便修正。
        /// </summary>
        private static List<string> ParseCodes(string documentName, string text)
        {
            var codes = SplitList(text);
            foreach (var code in codes.Where(code => !IsKnownCode(code)))
            {
                Logger.Warn($"知識文件「{documentName}」的權限代碼不存在：{code}");
            }

            return codes;
        }

        private static bool IsKnownCode(string code)
        {
            if (code == AiUserPermissions.Everyone)
            {
                return true;
            }

            return code.StartsWith(AiUserPermissions.PartnerPrefix, StringComparison.Ordinal)
                ? Enum.IsDefined(typeof(AuthorityPartner), code.Substring(AiUserPermissions.PartnerPrefix.Length))
                : Enum.IsDefined(typeof(EnumTax.Authority), code);
        }

        private static List<string> SplitList(string text)
        {
            return text.Split(ListSeparators, StringSplitOptions.RemoveEmptyEntries)
                .Select(item => item.Trim())
                .Where(item => item.Length > 0)
                .ToList();
        }

        /// <summary>
        /// 取「功能概要」下的第一個項目作為摘要；沒有時取第一段非標題文字。
        /// </summary>
        private static string ReadSummary(IEnumerable<string> content)
        {
            var lines = content
                .Select(line => line.Trim())
                .Where(line => line.Length > 0)
                .ToList();

            var overviewIndex = lines.FindIndex(line => line.StartsWith("## ", StringComparison.Ordinal) && line.Contains("功能概要"));
            var candidates = overviewIndex >= 0 ? lines.Skip(overviewIndex + 1) : lines;
            var summary = candidates.FirstOrDefault(line => !line.StartsWith("#", StringComparison.Ordinal)) ?? string.Empty;
            summary = summary.TrimStart('-', ' ').Replace("**", string.Empty);
            return summary.Length <= SummaryMaxLength ? summary : summary.Substring(0, SummaryMaxLength);
        }
    }
}
