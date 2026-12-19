using Service.Files;
using JETFTAX.Extensions;
using JETFTAX.Models.PostClearance;
using Service.EnumTax;
using Service.Models;
using Service.Models.SeaClearanceCreate;
using Service.Services;
using Service.Services.ErrorOrderSend;
using Service.Services.SeaClearance;
using System;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class SeaClearanceCreateController : Controller
    {
        private readonly FileDownloadService _downloads;
        private readonly FileStorageService _storage;
        private readonly ICurrentUser _currentUser;
        private readonly SeaClearanceCreateService _seaClearanceCreateService;

        private readonly SeaClearanceService _seaClearanceService;

        

        public SeaClearanceCreateController(
            SeaClearanceCreateService seaClearanceCreateService,
            SeaClearanceService seaClearanceService,
            ICurrentUser currentUser,
            FileDownloadService downloads,
            FileStorageService storage)
        {
            _downloads = downloads;
            _storage = storage;
            _currentUser = currentUser;
            _seaClearanceCreateService = seaClearanceCreateService;
            _seaClearanceService = seaClearanceService;
        }


        // GET: SeaClearanceCreate
        [UserAuthorize(Authority.SeaClearanceCreate)]
        public ActionResult Index()
        {
            return View();
        }

        [HttpPost]
        [UserAuthorize(Authority.SeaClearanceCreate)]
        public JsonResult SearchData(SeaClearanceCreateRequest request)
        {
            try
            {
                var result = _seaClearanceCreateService.GetSeaClearance(request);

                return Json(new
                {
                    Data = result.Data,
                    TotalCount = result.TotalCount
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    error = ex.Message
                }, JsonRequestBehavior.AllowGet);
            }
        }

        /// <summary>
        /// 上傳後段報關建檔
        /// </summary>
        /// <param name="file"></param>
        /// <param name="dataDate"></param>
        /// <returns></returns>
        [HttpPost]
        [UserAuthorize(Authority.SeaClearanceCreate)]
        public async Task<JsonResult> UploadFile(HttpPostedFileBase file, string dataDate)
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
                        resopnseModel = await _seaClearanceCreateService.UploadFileAsync(filePath, dataDate, _currentUser.UserId);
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

            return Json(resopnseModel, JsonRequestBehavior.AllowGet);
        }

        /// <summary>
        /// 取得上傳結果
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [UserAuthorize(Authority.SeaClearanceCreate)]
        public ActionResult GetUploadResult(int id)
        { 
            var result = _seaClearanceCreateService.GetUploadResult(id);

            return Json(result, JsonRequestBehavior.AllowGet);
        }

        /// <summary>
        /// 下載
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [UserAuthorize(Authority.SeaClearanceCreate)]
        public ActionResult SeaClearanceDetailExcel(int id)
        {
            var workbook = _seaClearanceService.SeaClearanceForIdExcel(id);

            string fileName = $"{id}海快後段報關建檔_明細.xlsx";

            var handle = _downloads.Save(workbook);

            return new JsonResult()
            {
                Data = new { fileGuid = handle, fileName = fileName, msg = "" }
            };
        }
    }
}
