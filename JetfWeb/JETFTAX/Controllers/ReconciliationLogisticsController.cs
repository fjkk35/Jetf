using NLog;
using Service.Files;
using JETFTAX.Extensions;
using Service.EnumTax;
using Service.Extensions;
using Service.Models;
using Service.Services;
using Service.Services.ReconciliationLogistics;
using Service.Services.ReconciliationLogistics.Domain;
using System;
using System.IO;
using System.Linq;
using System.Threading;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    /// <summary>
    /// 物流銷帳控制器。
    /// </summary>
    public sealed class ReconciliationLogisticsController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileDownloadService _downloads;
        private readonly FileStorageService _storage;
        private readonly ICurrentUser _currentUser;
        private readonly ReconciliationLogisticsService _service;
        private static readonly SemaphoreSlim UploadSemaphore =
            new SemaphoreSlim(1, 1);
        private static string UploadExecutingUserId = string.Empty;

        /// <summary>
        /// 建立物流銷帳控制器。
        /// </summary>
        /// <param name="service">物流銷帳服務。</param>
        /// <param name="currentUser">目前登入者資訊。</param>
        /// <param name="downloads">一次性下載服務。</param>
        /// <param name="storage">上傳檔案與範例檔案管理。</param>
        public ReconciliationLogisticsController(
            ReconciliationLogisticsService service,
            ICurrentUser currentUser,
            FileDownloadService downloads,
            FileStorageService storage)
        {
            _downloads = downloads;
            _storage = storage;
            _currentUser = currentUser;
            _service = service;
        }

        /// <summary>
        /// 顯示物流銷帳頁面。
        /// </summary>
        /// <returns>物流銷帳頁面。</returns>
        [UserAuthorize(Authority.ReconciliationLogistics)]
        public ActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// 取得支援的物流公司選項。
        /// </summary>
        /// <returns>物流公司下拉選項。</returns>
        [HttpGet]
        [UserAuthorize(Authority.ReconciliationLogistics)]
        public JsonResult GetCompanies()
        {
            try
            {
                var options = Enum.GetValues(typeof(ReconciliationLogisticsCompany))
                    .Cast<ReconciliationLogisticsCompany>()
                    .Select(x => new
                    {
                        Value = ((int)x).ToString(),
                        Text = x.ToDescription(),
                        FileExtension = string.Join(",", GetSupportedFileExtensions(x))
                    })
                    .ToList();

                return Json(new ResponseModel(options));
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "取得支援的物流公司選項時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 取得物流銷帳狀態下拉選項。
        /// </summary>
        /// <returns>物流銷帳狀態下拉選項。</returns>
        [HttpGet]
        [UserAuthorize(Authority.ReconciliationLogistics)]
        public JsonResult GetStatuses()
        {
            try
            {
                var options = Enum
                    .GetValues(typeof(ReconciliationLogisticsResultStatus))
                    .Cast<ReconciliationLogisticsResultStatus>()
                    .Select(x => new
                    {
                        Value = ((int)x).ToString(),
                        Text = x.ToDescription()
                    })
                    .ToList();

                return Json(new ResponseModel(options));
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "取得物流銷帳狀態下拉選項時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 分頁查詢物流銷帳紀錄。
        /// </summary>
        /// <param name="request">查詢條件。</param>
        /// <returns>物流銷帳分頁資料。</returns>
        [HttpPost]
        [UserAuthorize(Authority.ReconciliationLogistics)]
        public JsonResult Search(ReconciliationLogisticsQueryRequest request)
        {
            try
            {
                return Json(new ResponseModel(_service.Search(request)));
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "分頁查詢物流銷帳紀錄時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 上傳物流銷帳檔案。
        /// </summary>
        /// <param name="file">上傳檔案。</param>
        /// <param name="company">物流公司。</param>
        /// <param name="repaymentDate">回款日期。</param>
        /// <returns>上傳與銷帳結果。</returns>
        [HttpPost]
        [UserAuthorize(Authority.ReconciliationLogistics)]
        public JsonResult Upload(
            IFormFile file,
            ReconciliationLogisticsCompany? company,
            DateTime? repaymentDate)
        {
            var responseModel = new ResponseModel();
            if (!UploadSemaphore.Wait(0))
            {
                responseModel.status = Status.error;
                responseModel.msg =
                    $"[{UploadExecutingUserId}]正在執行物流銷帳，請等待執行完成後再試";
                return Json(responseModel);
            }

            try
            {
                UploadExecutingUserId = _currentUser.UserId;

                if (!repaymentDate.HasValue)
                {
                    return Json(new ResponseModel("請選擇回款日期"));
                }

                if (!company.HasValue ||
                    !Enum.IsDefined(typeof(ReconciliationLogisticsCompany), company.Value))
                {
                    return Json(new ResponseModel("請選擇物流公司"));
                }

                if (!file.HasContent())
                {
                    return Json(new ResponseModel("請選擇檔案"));
                }

                var uploadedExtension = Path.GetExtension(file.FileName);
                var supportedExtensions = GetSupportedFileExtensions(company.Value);
                if (!string.Equals(
                    uploadedExtension,
                    supportedExtensions.FirstOrDefault(extension =>
                        string.Equals(extension, uploadedExtension, StringComparison.OrdinalIgnoreCase)),
                    StringComparison.OrdinalIgnoreCase))
                {
                    return Json(new ResponseModel(
                        $"{company.Value.ToDescription()}上傳檔案副檔名需為 " +
                        string.Join("、", supportedExtensions.Select(extension => extension.TrimStart('.')))));
                }

                // 保留原始上傳檔案，檔名加入時間避免同名檔案互相覆蓋。
                var savedFileName =
                    $"{Path.GetFileNameWithoutExtension(file.FileName)}_" +
                    $"{DateTime.Now:yyyyMMddHHmmssfff}{uploadedExtension.ToLowerInvariant()}";
                var savedFilePath = _storage.SaveUpload(file, savedFileName);

                ResponseModel response;
                using (var fileStream = System.IO.File.OpenRead(savedFilePath))
                {
                    response = _service.Upload(
                        fileStream,
                        Path.GetFileName(savedFilePath),
                        company.Value,
                        repaymentDate.Value);
                }
                var result = response.ReturnObject as ReconciliationLogisticsUploadResult;
                if (result != null && (result.Results.Any() || result.Data.Any()))
                {
                    try
                    {
                        // 直接使用本次完整結果產生 Excel，包含未寫入資料庫的驗證及比對失敗明細。
                        var fileBytes = _service.ExportExcel(
                            result,
                            company.Value,
                            repaymentDate.Value);
                        result.FileName = $"物流銷帳結果_{DateTime.Now:yyyyMMddHHmmss}.xlsx";

                        result.FileGuid = _downloads.Save(fileBytes);
                    }
                    catch (Exception ex)
                    {
                        Logger.Error(ex, "上傳物流銷帳檔案時發生錯誤");
                        // Excel 產生失敗不改變原本的銷帳或驗證結果，避免成功資料被誤判為整批失敗。
                        result.FileGuid = null;
                        result.FileName = null;
                        result.ExcelErrorMessage = response.IsSuccess
                            ? $"銷帳處理已完成，但 Excel 產生失敗：{ex.GetBaseException().Message}"
                            : $"Excel 產生失敗：{ex.GetBaseException().Message}";
                        response.msg = $"{result.Message}；{result.ExcelErrorMessage}";
                    }
                }

                return Json(response);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "上傳物流銷帳檔案時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
            finally
            {
                UploadExecutingUserId = string.Empty;
                UploadSemaphore.Release();
            }
        }

        /// <summary>
        /// 重新銷帳指定日期區間內查無物流貨號的資料。
        /// </summary>
        /// <param name="request">日期區間及物流公司條件。</param>
        /// <returns>重新銷帳統計結果。</returns>
        [HttpPost]
        [UserAuthorize(Authority.ReconciliationLogistics)]
        public JsonResult RetryNotFound(
            ReconciliationLogisticsRetryRequest request)
        {
            var responseModel = new ResponseModel();
            if (!UploadSemaphore.Wait(0))
            {
                responseModel.status = Status.error;
                responseModel.msg =
                    $"[{UploadExecutingUserId}]正在執行物流銷帳，請等待執行完成後再試";
                return Json(responseModel);
            }

            try
            {
                UploadExecutingUserId = _currentUser.UserId;
                return Json(_service.RetryFeeMasterNotFound(request));
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "重新銷帳指定日期區間內查無物流貨號的資料時發生錯誤");
                return Json(new ResponseModel($"重新銷帳失敗：{ex.GetBaseException().Message}"));
            }
            finally
            {
                UploadExecutingUserId = string.Empty;
                UploadSemaphore.Release();
            }
        }

        /// <summary>
        /// 上傳物流檔案並產生比對明細 Excel，不會寫入銷帳資料。
        /// </summary>
        /// <param name="file">物流上傳檔案。</param>
        /// <param name="company">物流公司。</param>
        /// <returns>比對明細下載檔案資訊。</returns>
        [HttpPost]
        [UserAuthorize(Authority.ReconciliationLogistics)]
        public JsonResult CompareDetail(
            IFormFile file,
            ReconciliationLogisticsCompany? company)
        {
            try
            {
                var expectedExtension = company.HasValue
                    ? string.Join(
                        "、",
                        GetSupportedFileExtensions(company.Value)
                            .Select(extension => extension.TrimStart('.')))
                    : string.Empty;

                if (!company.HasValue ||
                    !Enum.IsDefined(typeof(ReconciliationLogisticsCompany), company.Value))
                {
                    return Json(new ResponseModel("請選擇物流公司"));
                }

                if (!file.HasContent())
                {
                    return Json(new ResponseModel("請選擇檔案"));
                }

                var uploadedExtension = Path.GetExtension(file.FileName);
                var supportedExtensions = GetSupportedFileExtensions(company.Value);
                if (!string.Equals(
                    uploadedExtension,
                    supportedExtensions.FirstOrDefault(extension =>
                        string.Equals(extension, uploadedExtension, StringComparison.OrdinalIgnoreCase)),
                    StringComparison.OrdinalIgnoreCase))
                {
                    return Json(new ResponseModel(
                        $"{company.Value.ToDescription()}上傳檔案副檔名需為 {expectedExtension.TrimStart('.')}"));
                }

                var fileBytes = _service.CreateComparisonExcel(file.GetUploadStream(), company.Value);
                var fileName = $"物流銷帳比對明細_{DateTime.Now:yyyyMMddHHmmss}.xlsx";
                var fileGuid = _downloads.Save(fileBytes);

                return Json(new ResponseModel(
                    new ReconciliationLogisticsComparisonFileResult
                    {
                        FileGuid = fileGuid,
                        FileName = fileName
                    }));
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "上傳物流檔案並產生比對明細 Excel時發生錯誤");
                return Json(new ResponseModel($"比對明細產生失敗：{ex.GetBaseException().Message}"));
            }
        }

        /// <summary>
        /// 取得物流公司支援的上傳檔案副檔名。
        /// </summary>
        /// <param name="company">物流公司。</param>
        /// <returns>支援的檔案副檔名。</returns>
        private static string[] GetSupportedFileExtensions(
            ReconciliationLogisticsCompany company)
        {
            if (company == ReconciliationLogisticsCompany.Ktj)
            {
                return new[] { ".csv" };
            }

            if (company == ReconciliationLogisticsCompany.Hct)
            {
                return new[] { ".xls", ".xlsx" };
            }

            return new[] { ".xlsx" };
        }

    }
}
