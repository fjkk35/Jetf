using Service.Files;
using JETFTAX.Extensions;
using JETFTAX.Models;
using Service.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Web;
using System.Web.Mvc;
using Service.Services;
using static JETFTAX.Controllers.AccountController;
using NPOI.SS.UserModel;
using Service.EnumTax;

namespace JETFTAX.Controllers
{
    public class UploadController : BaseController
    {
        private readonly FileDownloadService _downloads;
        private readonly FileStorageService _storage;
        private readonly ICurrentUser _currentUser;
        private readonly UploadService _uploadService;

        public UploadController(
            UploadService uploadService,
            ICurrentUser currentUser,
            FileDownloadService downloads,
            FileStorageService storage)
        {
            _downloads = downloads;
            _storage = storage;
            _currentUser = currentUser;
            _uploadService = uploadService;
        }


        /// <summary>
        /// 2-1.G類資料上傳
        /// </summary>
        /// <returns></returns>
        //[UserAuthorize("1", "2")]
        [UserAuthorize(Authority.UploadSeaTax)]
        public ActionResult SeataxG()
        {
            SeataxViewModel vm = new SeataxViewModel();
            vm.date = DateTime.Now.ToString("yyyy-MM-dd");
            return View(vm);
        }

        /// <summary>
        /// 2-1.G類資料上傳-檔案
        /// </summary>
        /// <param name="file"></param>
        /// <param name="vm"></param>
        /// <returns></returns>
        //[UserAuthorize("1", "2")]
        [UserAuthorize(Authority.UploadSeaTaxG)]
        public JsonResult UploadFileG(HttpPostedFileBase file, SeataxViewModel vm)
        {
            ResponseModel resopnseModel = new ResponseModel();
            try
            {
                string fileType, filePath, date;
                date = Convert.ToDateTime(vm.date).ToString("yyyyMMdd");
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

                        resopnseModel = _uploadService.UploadFileG(date, filePath, _currentUser.UserId);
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
                resopnseModel.status = Status.error;
                resopnseModel.msg = ex.Message;
            }

            return Json(resopnseModel);
        }

        /// <summary>
        /// 3-7.菜鳥包稅稅金方式修改上傳
        /// </summary>
        /// <returns></returns>
        //[UserAuthorize("1", "2")]
        [UserAuthorize(Authority.UploadCainiaoModifyTax)]
        public ActionResult CainiaoTaxEdit()
        {
            CainiaoTaxEditViewModel vm = new CainiaoTaxEditViewModel();
            List<SelectListItem> sourceList = new List<SelectListItem>();
            sourceList.Add(new SelectListItem() { Text = "海運", Value = "Sea" });
            sourceList.Add(new SelectListItem() { Text = "空運", Value = "Etl" });

            List<SelectListItem> columnList = new List<SelectListItem>();
            columnList.Add(new SelectListItem() { Text = "分提單號", Value = "TrackingNo" });
            columnList.Add(new SelectListItem() { Text = "物流貨號", Value = "JetfSerial" });

            vm.ddlSourceList = sourceList;
            vm.ddlColumnList = columnList;
            return View(vm);
        }

        /// <summary>
        /// 3-7.菜鳥包稅稅金方式修改上傳
        /// </summary>
        /// <returns></returns>
        //[UserAuthorize("1", "2")]
        [UserAuthorize(Authority.UploadCainiaoModifyTax)]
        [HttpPost]
        public ActionResult CainiaoTaxEdit(HttpPostedFileBase file, CainiaoTaxEditViewModel vm)
        {
            ResponseModel resopnseModel = new ResponseModel();
            try
            {
                string fileType, filePath,source, column;
                source = vm.Source;
                column = vm.Column;

                if (file.HasContent())
                {
                    fileType = Path.GetExtension(file.FileName);
                    if (fileType != ".xlsx")
                    {
                        resopnseModel.status = Status.error;
                        resopnseModel.msg = "副檔名需為xlsx";
                    }

                    if (source == "Etl" && column == "JetfSerial")
                    {
                        resopnseModel.status = Status.error;
                        resopnseModel.msg = "空運無上傳物流貨號欄位";
                    }

                    if (resopnseModel.status != Status.error)
                    {
                        filePath = _storage.SaveUpload(file);
                        //寫入資料
                        resopnseModel = _uploadService.CainiaoTaxEdit(filePath, Path.GetFileName(filePath), source, column, _currentUser.UserId);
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
                resopnseModel.status = Status.error;
                resopnseModel.msg = ex.Message;
            }

            return Json(resopnseModel);
        }

        /// <summary>
        /// 3-7.菜鳥包稅稅金方式修改上傳Excel
        /// </summary>
        /// <param name="upload_time"></param>
        /// <param name="upload_ope"></param>
        /// <returns></returns>
        [UserAuthorize(Authority.UploadCainiaoModifyTax)]
        public ActionResult CainiaoTaxEditExcel(string source,string column,string upload_time, string upload_ope)
        {
            string fileName = "";
            var handle = string.Empty;
            string msg = "";
            IWorkbook workbook;
            try
            {
                workbook = _uploadService.GetCainiaoTaxEditWorkbook(source, column, upload_time, upload_ope);
                fileName = $"菜鳥包稅稅金方式修改_{DateTime.Now.ToString("yyyyMMddHHmmss")}.xlsx";
                handle = _downloads.Save(workbook);
            }
            catch (Exception ex)
            {
                msg = ex.Message;
            }

            return Json(new { fileGuid = handle, fileName = fileName, msg = msg });
        }

        /// <summary>
        ///5-4.回倉重出貨明細表上傳
        /// </summary>
        /// <returns></returns>
        //[UserAuthorize("1", "2")]

        //[LoginFilter]
        //public ActionResult AgainCargo()
        //{
        //    return View();
        //}

        ///// <summary>
        ///// 5-4.回倉重出貨明細表上傳
        ///// </summary>
        ///// <param name="file"></param>
        ///// <param name="vm"></param>
        ///// <returns></returns>
        ////[UserAuthorize("1", "2")]
        //[LoginFilter]
        //public JsonResult AgainCargo(HttpPostedFileBase file)
        //{
        //    ResopnseModel resopnseModel = new ResopnseModel();
        //    try
        //    {
        //        string fileType, fileName, filePath;
        //        if (file != null)
        //        {
        //            if (file.ContentLength > 0)
        //            {
        //                fileType = Path.GetExtension(file.FileName);
        //                if (fileType != ".xlsx")
        //                {
        //                    resopnseModel.status = Status.error;
        //                    resopnseModel.msg = "[匯款檔]副檔名需為xlsx";
        //                }

        //                if (resopnseModel.status != Status.error)
        //                {
        //                    fileName = $"{Path.GetFileNameWithoutExtension(file.FileName)}_{DateTime.Now.ToString("yyyyMMddHHmmss")}{Path.GetExtension(file.FileName)}";
        //                    filePath = Path.Combine(Server.MapPath("~/UploadFIle"), fileName);
        //                    file.SaveAs(filePath);

        //                    resopnseModel = _uploadService.UploadFileAgainCargo(filePath, _currentUser.UserId);
        //                }
        //            }
        //        }
        //        else
        //        {
        //            resopnseModel.status = Status.error;
        //            resopnseModel.msg = "未選擇檔案";
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        resopnseModel.status = Status.error;
        //        resopnseModel.msg = ex.Message;
        //    }

        //    return Json(resopnseModel);
        //}

    }
}
