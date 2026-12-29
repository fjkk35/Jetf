using NLog;
using Service.Files;
using JETFTAX.Extensions;
using NPOI.SS.UserModel;
using Service.EnumTax;
using Service.Models;
using Service.Services;
using System;
using System.IO;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class InvoiceController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileDownloadService _downloads;
        private readonly FileStorageService _storage;
        private readonly ICurrentUser _currentUser;
        private readonly InvoiceService _invoiceService;

        public InvoiceController(
            InvoiceService invoiceService,
            ICurrentUser currentUser,
            FileDownloadService downloads,
            FileStorageService storage)
        {
            _downloads = downloads;
            _storage = storage;
            _currentUser = currentUser;
            _invoiceService = invoiceService;
        }


        /// <summary>
        /// 6-1.開立電子發票作業
        /// </summary>
        /// <returns></returns>
        [UserAuthorize(Authority.InvoiceProcessing)]
        public ActionResult InvoiceWork()
        {
            return View();
        }

        /// <summary>
        /// 6-1.開立電子發票作業
        /// </summary>
        /// <param name="file"></param>
        /// <param name="vm"></param>
        /// <returns></returns>
        [HttpPost]
        [UserAuthorize(Authority.InvoiceProcessing)]
        public JsonResult InvoiceWork(IFormFile file)
        {
            ResponseModel resopnseModel = new ResponseModel();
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
                    }

                    if (resopnseModel.status != Status.error)
                    {
                        filePath = _storage.SaveUpload(file);
                        //寫入資料
                        resopnseModel = _invoiceService.InvoiceWork(filePath, Path.GetFileName(filePath), _currentUser.UserId);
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
                Logger.Error(ex, "6-1.開立電子發票作業時發生錯誤");
                resopnseModel.status = Status.error;
                resopnseModel.msg = ex.Message;
            }

            return Json(resopnseModel);
        }

        /// <summary>
        /// 6-1.開立電子發票作業Excel
        /// </summary>
        /// <param name="upload_time"></param>
        /// <param name="upload_ope"></param>
        /// <returns></returns>
        [UserAuthorize(Authority.InvoiceProcessing)]
        public ActionResult InvoiceWorkExcel(string upload_time, string upload_ope)
        {
            string fileName = "";
            var handle = string.Empty;
            string msg = "";
            IWorkbook workbook;
            try
            {
                workbook = _invoiceService.GetInvoiceWorkWorkbook(upload_time, upload_ope);
                fileName = $"{DateTime.Now.ToString("yyyyMMdd")}開立電子發票作業_{DateTime.Now.ToString("HHmmss")}.xlsx";
                handle = _downloads.Save(workbook);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "6-1.開立電子發票作業Excel時發生錯誤");
                msg = ex.Message;
            }

            return Json(new { fileGuid = handle, fileName = fileName, msg = msg });
        }
    }
}