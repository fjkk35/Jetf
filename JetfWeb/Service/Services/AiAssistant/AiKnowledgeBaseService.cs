using Service.Models.AiAssistant;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Service.Services.AiAssistant
{
    /// <summary>
    /// 讀取 AI 助手的知識文件（App_Data/AiKnowledge 下的 Markdown 檔）。
    /// </summary>
    public class AiKnowledgeBaseService
    {
        private const string FileExtension = ".md";
        private const int SummaryMaxLength = 200;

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
        /// 列出所有知識文件與摘要，依名稱排序。
        /// </summary>
        public List<AiKnowledgeDocument> ListDocuments()
        {
            if (string.IsNullOrWhiteSpace(_options.KnowledgeDirectory) || !Directory.Exists(_options.KnowledgeDirectory))
            {
                return new List<AiKnowledgeDocument>();
            }

            return Directory.GetFiles(_options.KnowledgeDirectory, $"*{FileExtension}")
                .Select(path => new AiKnowledgeDocument
                {
                    Name = Path.GetFileNameWithoutExtension(path),
                    Summary = ReadSummary(path)
                })
                .OrderBy(document => document.Name, StringComparer.Ordinal)
                .ToList();
        }

        /// <summary>
        /// 讀取指定名稱的知識文件內容；不存在時回傳 null。
        /// </summary>
        /// <param name="name">文件名稱（不含副檔名）。</param>
        public string ReadDocument(string name)
        {
            // 只接受目錄中實際存在的文件名稱，避免路徑跳脫讀到其他檔案。
            var document = ListDocuments().FirstOrDefault(item => string.Equals(item.Name, name?.Trim(), StringComparison.OrdinalIgnoreCase));
            if (document == null)
            {
                return null;
            }

            return File.ReadAllText(Path.Combine(_options.KnowledgeDirectory, $"{document.Name}{FileExtension}"), Encoding.UTF8);
        }

        /// <summary>
        /// 取「功能概要」下的第一個項目作為摘要；沒有時取第一段非標題文字。
        /// </summary>
        private static string ReadSummary(string path)
        {
            var lines = File.ReadAllLines(path, Encoding.UTF8)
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
