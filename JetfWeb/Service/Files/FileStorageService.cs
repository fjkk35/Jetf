using System;
using System.Collections.Generic;
using System.IO;

namespace Service.Files
{
    /// <summary>
    /// 管理匯入原檔、處置附件和範例檔。三者的保存位置與下載暫存目錄分開。
    /// </summary>
    public sealed class FileStorageService
    {
        private static readonly HashSet<string> ImportExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".xls", ".xlsx", ".csv", ".txt"
        };

        private readonly string _uploadDirectory;
        private readonly string _attachmentDirectory;
        private readonly string _exampleDirectory;

        public FileStorageService(string uploadDirectory, string attachmentDirectory, string exampleDirectory)
        {
            _uploadDirectory = Path.GetFullPath(uploadDirectory);
            _attachmentDirectory = Path.GetFullPath(attachmentDirectory);
            _exampleDirectory = Path.GetFullPath(exampleDirectory);
        }

        /// <summary>匯入功能可保留原有的特殊命名規則，回傳實際寫入路徑。</summary>
        public string SaveUpload(Stream source, string originalName, string storedName = null)
        {
            var extension = Path.GetExtension(originalName);
            if (!ImportExtensions.Contains(extension) ||
                (storedName != null && !string.Equals(Path.GetExtension(storedName), extension, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidDataException("不支援的上傳檔案格式。");

            return Save(_uploadDirectory, source, storedName ?? TimestampName(originalName));
        }

        /// <summary>處置附件存放於網站之外，沿用原有的附件格式。</summary>
        public string SaveAttachment(Stream source, string originalName)
        {
            return Save(_attachmentDirectory, source, TimestampName(originalName));
        }

        private static string TimestampName(string originalName)
        {
            return $"{Path.GetFileNameWithoutExtension(originalName)}_{DateTime.Now:yyyyMMddHHmmss}{Path.GetExtension(originalName)}";
        }

        private static string Save(string directory, Stream source, string name)
        {
            if (source == null || !source.CanRead) throw new InvalidDataException("無法讀取上傳檔案。");
            if (string.IsNullOrWhiteSpace(name) || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
                name.EndsWith(".") || name.EndsWith(" "))
                throw new InvalidDataException("無效的上傳檔名。");

            if (source.CanSeek) source.Position = 0;
            Directory.CreateDirectory(directory);
            var path = Path.Combine(directory, name);
            FileStream target;
            try
            {
                target = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            }
            catch (IOException) when (File.Exists(path))
            {
                // 同秒同名或同批重複檔名也不可覆寫先前的檔案。
                var uniqueName = $"{Path.GetFileNameWithoutExtension(name)}_{Guid.NewGuid():N}{Path.GetExtension(name)}";
                path = Path.Combine(directory, uniqueName);
                target = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            }

            try
            {
                using (target)
                {
                    source.CopyTo(target);
                    if (target.Length == 0) throw new InvalidDataException("上傳檔案沒有內容。");
                }
                return path;
            }
            catch
            {
                File.Delete(path);
                throw;
            }
        }

        /// <summary>僅供匯入完成後原本就需要刪除原檔的功能使用。</summary>
        public void DeleteUpload(string path)
        {
            var localPath = ResolveFile(_uploadDirectory, path);
            if (localPath != null) File.Delete(localPath);
        }

        public Stream OpenExample(string path) => Open(_exampleDirectory, path);

        public Stream OpenAttachment(string path) => Open(_attachmentDirectory, path);

        private static Stream Open(string directory, string path)
        {
            var localPath = ResolveFile(directory, path);
            if (localPath == null || !File.Exists(localPath)) return null;
            if ((File.GetAttributes(localPath) & FileAttributes.ReparsePoint) != 0) return null;
            return File.OpenRead(localPath);
        }

        // 舊連結帶有完整路徑，新連結只需檔名。只接受指定目錄下的直接子檔案。
        private static string ResolveFile(string directory, string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return null;
            try
            {
                var name = Path.GetFileName(path);
                if (string.IsNullOrWhiteSpace(name) || name == "." || name == ".." ||
                    name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return null;
                var localPath = Path.Combine(directory, name);
                if (path == name) return localPath;
                return Path.IsPathRooted(path) &&
                       string.Equals(Path.GetFullPath(path), localPath, StringComparison.OrdinalIgnoreCase)
                    ? localPath : null;
            }
            catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is PathTooLongException)
            {
                return null;
            }
        }
    }
}
