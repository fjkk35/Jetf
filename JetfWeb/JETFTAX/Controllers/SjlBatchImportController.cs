using NLog;
using Service.Files;
using JETFTAX.Extensions;
using Service.EnumTax;
using Service.Models;
using Service.Services.SjlBatchImport;
using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class SjlBatchImportController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileStorageService _storage;
        private readonly SjlBatchImportService _sjlBatchImportService;

        public SjlBatchImportController(SjlBatchImportService sjlBatchImportService, FileStorageService storage)
        {
            _storage = storage;
            _sjlBatchImportService = sjlBatchImportService;
        }

        // GET: SjlBatchImport
        [UserAuthorize(Authority.SjlBatchImport)]
        public ActionResult Index()
        {
            return View();
        }

        [UserAuthorize(Authority.SjlBatchImport)]
        public ActionResult Search()
        {
            return View();
        }

        /// <summary>
        /// 上傳捷利托運資料。
        /// </summary>
        [HttpPost]
        [UserAuthorize(Authority.SjlBatchImport)]
        public JsonResult Upload(IFormFile[] files)
        {
            ResponseModel resopnseModel = new ResponseModel();
            try
            {
                var uploadFiles = GetUploadFiles(files);
                var selectedFileCount = GetSelectedFileCount();
                if (selectedFileCount.HasValue && selectedFileCount.Value != uploadFiles.Count)
                {
                    resopnseModel.status = Status.error;
                    resopnseModel.msg = $"本次選擇 {selectedFileCount.Value} 個檔案，但後端僅收到 {uploadFiles.Count} 個檔案，請重新選擇檔案後再上傳";
                    return Json(resopnseModel);
                }

                if (uploadFiles.Count == 0)
                {
                    resopnseModel.status = Status.error;
                    resopnseModel.msg = "未選擇檔案";
                    return Json(resopnseModel);
                }

                foreach (var file in uploadFiles)
                {
                    var fileType = Path.GetExtension(file.FileName);
                    if (!string.Equals(fileType, ".xlsx", StringComparison.OrdinalIgnoreCase))
                    {
                        resopnseModel.status = Status.error;
                        resopnseModel.msg = "副檔名需為 xlsx";
                        return Json(resopnseModel);
                    }
                }


                var savedFiles = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                var uploadTime = DateTime.Now;
                for (var i = 0; i < uploadFiles.Count; i++)
                {
                    var file = uploadFiles[i];
                    var fileName = $"{Path.GetFileNameWithoutExtension(file.FileName)}_{uploadTime:yyyyMMddHHmmssfff}_{i + 1}{Path.GetExtension(file.FileName)}";
                    var filePath = _storage.SaveUpload(file, fileName);
                    savedFiles.Add(filePath, Path.GetFileName(file.FileName));
                }

                resopnseModel = _sjlBatchImportService.Upload(savedFiles);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "上傳捷利托運資料時發生錯誤");
                resopnseModel.status = Status.error;
                resopnseModel.msg = ex.Message;
            }

            return Json(resopnseModel);
        }

        private List<IFormFile> GetUploadFiles(IFormFile[] boundFiles)
        {
            var boundFileList = new List<IFormFile>();
            if (boundFiles != null)
            {
                foreach (var file in boundFiles)
                {
                    if (file.HasContent())
                    {
                        boundFileList.Add(file);
                    }
                }
            }

            var requestFileList = new List<IFormFile>();
            foreach (var file in Request.Form.Files)
            {
                if (file.HasContent())
                {
                    requestFileList.Add(file);
                }
            }

            return requestFileList.Count >= boundFileList.Count
                ? requestFileList
                : boundFileList;
        }

        private int? GetSelectedFileCount()
        {
            int fileCount;
            if (int.TryParse(Request.Form["fileCount"], out fileCount) && fileCount > 0)
            {
                return fileCount;
            }

            return null;
        }

        [HttpPost]
        [UserAuthorize(Authority.SjlBatchImport)]
        public JsonResult SearchData(Service.Services.SjlBatchImport.Domain.SjlBatchImportSearchRequest request)
        {
            try
            {
                var result = _sjlBatchImportService.GetSearchData(request);
                return Json(new
                {
                    Data = result.Data,
                    TotalCount = result.TotalCount
                });
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "SjlBatchImportController.SearchData 發生錯誤");
                return Json(new
                {
                    error = ex.Message
                });
            }
        }

        [HttpPost]
        [UserAuthorize(Authority.SjlBatchImport)]
        public JsonResult UpdateTransName(Service.Services.SjlBatchImport.Domain.SjlShippingDataUpdateTransNameRequest request)
        {
            try
            {
                var result = _sjlBatchImportService.UpdateTransName(request);
                return Json(result);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "SjlBatchImportController.UpdateTransName 發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }
    }
}
