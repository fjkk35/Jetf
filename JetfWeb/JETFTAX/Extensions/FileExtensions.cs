using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;
using Service.Files;
using System.IO;

namespace JETFTAX.Extensions
{
    /// <summary>
    /// 在 MVC 邊界處理上傳檔案與直接下載的回應格式。
    /// </summary>
    public static class FileExtensions
    {
        public static bool HasContent(this IFormFile file)
        {
            return file != null && file.Length > 0;
        }

        public static Stream GetUploadStream(this IFormFile file)
        {
            if (!file.HasContent())
                throw new InvalidDataException("未選擇檔案");

            return file.OpenReadStream();
        }

        public static string SaveUpload(this FileStorageService storage, IFormFile file, string storedName = null)
        {
            return storage.SaveUpload(file.GetUploadStream(), file.FileName, storedName);
        }

        /// <summary>依副檔名取得內容類型，無法判斷時視為一般檔案。</summary>
        public static string GetContentType(string fileName)
            => new FileExtensionContentTypeProvider().TryGetContentType(fileName, out var contentType) ? contentType : "application/octet-stream";

        public static FileContentResult ExcelDownload(this byte[] content, string fileName)
        {
            return new FileContentResult(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")
            {
                FileDownloadName = fileName
            };
        }

        public static FileContentResult DownloadAttachment(this byte[] content, string fileName)
        {
            return new FileContentResult(content, "application/octet-stream") { FileDownloadName = fileName };
        }

        public static ActionResult DownloadAttachment(this Stream stream, string fileName)
        {
            if (stream == null) return new NotFoundResult();
            return new FileStreamResult(stream, "application/octet-stream") { FileDownloadName = fileName };
        }
    }
}
