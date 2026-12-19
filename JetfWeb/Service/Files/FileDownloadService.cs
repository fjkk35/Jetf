using NPOI.SS.UserModel;
using Service.Services;
using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace Service.Files
{
    /// <summary>
    /// 建立一次性下載識別碼，將檔案限定在產生報表的登入者及工作階段。
    /// </summary>
    public sealed class FileDownloadService
    {
        private readonly DownloadFileStore _store;
        private readonly ICurrentUser _user;
        private readonly string _sessionId;

        public FileDownloadService(DownloadFileStore store, ICurrentUser user, string sessionId)
        {
            _store = store;
            _user = user;
            _sessionId = sessionId;
        }

        /// <summary>直接寫入活頁簿，避免在 Session 中保存整份報表。</summary>
        public string Save(IWorkbook workbook)
        {
            if (workbook == null) throw new ArgumentNullException(nameof(workbook));
            return Save(stream => workbook.Write(stream));
        }

        /// <summary>儲存已產生的 Excel、PDF 或壓縮檔。</summary>
        public string Save(byte[] data)
        {
            if (data == null) return string.Empty;
            return Save(stream => stream.Write(data, 0, data.Length));
        }

        private string Save(Action<Stream> write)
        {
            if (!_user.IsAuthenticated || string.IsNullOrEmpty(_sessionId))
                throw new InvalidOperationException("登入逾時，請重新登入。");

            var id = Guid.NewGuid();
            _store.Write(GetKey(id), write);
            return id.ToString();
        }

        /// <summary>僅允許原工作階段取用，無效或已領取的識別碼回傳 null。</summary>
        public Stream OpenOnce(string fileGuid)
        {
            if (!_user.IsAuthenticated || string.IsNullOrEmpty(_sessionId) ||
                !Guid.TryParseExact(fileGuid, "D", out var id))
                return null;

            return _store.OpenOnce(GetKey(id));
        }

        // 實體檔名不包含使用者資料，也不採用前端傳入的路徑或檔名。
        private string GetKey(Guid id)
        {
            var input = Encoding.UTF8.GetBytes($"{_sessionId}:{_user.UserId}:{id:N}");
            using (var hash = SHA256.Create())
            {
                return BitConverter.ToString(hash.ComputeHash(input)).Replace("-", string.Empty);
            }
        }
    }
}
