using NLog;
using Service.Files;
using JETFTAX.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Service.Services.InvoiceNew;
using Service.Models;
using Service.Services;
using System.IO;
using NPOI.SS.UserModel;
using Service.EnumTax;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class InvoiceNewController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileDownloadService _downloads;
        private readonly FileStorageService _storage;
        private readonly ICurrentUser _currentUser;
        private readonly InvoiceNewService _invoiceNewService;

        public InvoiceNewController(
            InvoiceNewService invoiceNewService,
            ICurrentUser currentUser,
            FileDownloadService downloads,
            FileStorageService storage)
        {
            _downloads = downloads;
            _storage = storage;
            _currentUser = currentUser;
            _invoiceNewService = invoiceNewService;
        }

        /// <summary>
        /// 開立電子發票作業New
        /// </summary>
        /// <returns></returns>
        [UserAuthorize(Authority.InvoiceProcessing)]
        public ActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// 開立電子發票作業New上傳並匯出
        /// </summary>
        /// <param name="file"></param>
        /// <returns></returns>
        [HttpPost]
        [UserAuthorize(Authority.InvoiceProcessing)]
        public JsonResult InvoiceWorkNew(IFormFile file)
        {
            ResponseModel resopnseModel = new ResponseModel();
            string handle = "";
            string fileName = "";
            
            try
            {
                string fileType, filePath;
                if (file.HasContent())
                {
                    fileType = Path.GetExtension(file.FileName);
                    if (fileType != ".xlsx")
                    {
                        resopnseModel.status = Status.error;
                        resopnseModel.msg = "副檔名需為xlsx";
                        return Json(resopnseModel);
                    }

                    filePath = _storage.SaveUpload(file);

                    // 讀取檔案並直接產生 Excel
                    resopnseModel = _invoiceNewService.InvoiceWorkNew(filePath, Path.GetFileName(filePath), _currentUser.UserId);

                    if (resopnseModel.status == Status.success)
                    {
                        // 從 Service 取得已產生的 Workbook
                        IWorkbook workbook = resopnseModel.ReturnObject as IWorkbook;

                        if (workbook != null)
                        {
                            fileName = $"{DateTime.Now.ToString("yyyyMMdd")}開立電子發票作業New_{DateTime.Now.ToString("HHmmss")}.xlsx";

                            handle = _downloads.Save(workbook);

                            resopnseModel.msg = "處理成功";
                            resopnseModel.ReturnObject = new { fileGuid = handle, fileName = fileName };
                        }
                        else
                        {
                            resopnseModel.status = Status.error;
                            resopnseModel.msg = "產生檔案失敗";
                        }
                    }
                }
                else
                {
                    resopnseModel.status = Status.error;
                    resopnseModel.msg = "未選擇檔案";
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "開立電子發票作業New上傳並匯出時發生錯誤");
                resopnseModel.status = Status.error;
                resopnseModel.msg = ex.Message;
            }

            return Json(resopnseModel);
        }
    }
}