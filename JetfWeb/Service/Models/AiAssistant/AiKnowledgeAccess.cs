using System;
using System.Collections.Generic;
using System.Linq;

namespace Service.Models.AiAssistant
{
    /// <summary>
    /// 某個帳號在 AI 助手中可以使用的範圍：可讀的知識文件，以及可查詢的資料表、檢視與預存程序。
    /// 沒有列在有權限功能中的資料一律不開放。
    /// </summary>
    public sealed class AiKnowledgeAccess
    {
        private readonly HashSet<string> _objects;

        /// <summary>
        /// 建立帳號可以使用的範圍。
        /// </summary>
        /// <param name="documents">可讀的知識文件，內容已移除沒有權限的章節。</param>
        /// <param name="deniedFunctions">沒有權限的功能名稱。</param>
        /// <param name="objects">可查詢的物件，格式為「資料庫.名稱」。</param>
        public AiKnowledgeAccess(IReadOnlyList<AiKnowledgeDocument> documents, IReadOnlyList<string> deniedFunctions, IEnumerable<string> objects)
        {
            Documents = documents ?? throw new ArgumentNullException(nameof(documents));
            DeniedFunctions = deniedFunctions ?? throw new ArgumentNullException(nameof(deniedFunctions));
            _objects = new HashSet<string>(objects ?? Enumerable.Empty<string>(), StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// 可讀的知識文件，依名稱排序。
        /// </summary>
        public IReadOnlyList<AiKnowledgeDocument> Documents { get; }

        /// <summary>
        /// 沒有權限的功能名稱，讓 AI 能告訴使用者是權限不足，而不是查無資料。
        /// </summary>
        public IReadOnlyList<string> DeniedFunctions { get; }

        /// <summary>
        /// 可查詢的物件數量，用於記錄。
        /// </summary>
        public int ObjectCount => _objects.Count;

        /// <summary>
        /// 判斷資料表、檢視或程式物件是否屬於帳號有權限的功能。
        /// </summary>
        /// <param name="databaseName">資料庫名稱。</param>
        /// <param name="objectName">物件名稱。</param>
        public bool IsObjectAllowed(string databaseName, string objectName)
        {
            return _objects.Contains($"{databaseName?.Trim()}.{objectName?.Trim()}");
        }

        /// <summary>
        /// 物件不開放查詢時回給 AI 的訊息。
        /// </summary>
        /// <param name="databaseName">資料庫名稱。</param>
        /// <param name="objectName">物件名稱。</param>
        public static string DeniedMessage(string databaseName, string objectName)
        {
            return $"{databaseName}.{objectName} 不屬於此帳號有權限的功能，不開放查詢。不要改用其他資料表推算，請告訴使用者帳號沒有這項功能的權限，或這項資料不在 AI 助手的查詢範圍。";
        }
    }
}
