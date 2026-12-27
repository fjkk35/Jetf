using NLog;
using Service.Files;
using JETFTAX.Extensions;
using JETFTAX.Models.CainiaoHiLifeTax;
using Service.EnumTax;
using Service.Models;
using Service.Services;
using Service.Services.CainiaoHiLifeTax;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class CainiaoHiLifeTaxController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileDownloadService _downloads;
        private readonly FileStorageService _storage;
        private readonly ICurrentUser _currentUser;
        private readonly CainiaoHiLifeTaxService _cainiaoHiLifeTaxService;

        public CainiaoHiLifeTaxController(
            CainiaoHiLifeTaxService cainiaoHiLifeTaxService,
            ICurrentUser currentUser,
            FileDownloadService downloads,
            FileStorageService storage)
        {
            _downloads = downloads;
            _storage = storage;
            _currentUser = currentUser;
            _cainiaoHiLifeTaxService = cainiaoHiLifeTaxService;
        }

        [UserAuthorize(Authority.CainiaoHiLifeTax)]
        public ActionResult Index()
        {
            CainiaoHiLifeTaxViewModel vm = new CainiaoHiLifeTaxViewModel();
            List<SelectListItem> dateTimeList = new List<SelectListItem>();
            dateTimeList.Add(new SelectListItem() { Text = "前一天22:00-當日08:00", Value = "1" });
            dateTimeList.Add(new SelectListItem() { Text = "當日08:00-當日16:00", Value = "2" });
            dateTimeList.Add(new SelectListItem() { Text = "當日21:00-當日22:00", Value = "3" });
            vm.DateTimeList = dateTimeList;

            vm.StartDate = $"{DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd")} 22:00:00";
            vm.EndDate = $"{DateTime.Now.ToString("yyyy-MM-dd")} 08:00:00";

            return View(vm);
        }

        [HttpPost]
        [UserAuthorize(Authority.CainiaoHiLifeTax)]
        public ActionResult Download(CainiaoHiLifeTaxViewModel vm)
        {
            var handle = string.Empty;
            var fileName = $"菜鳥空快萊爾富稅金{DateTime.Now.ToString("yyyyMMddHHmmss")}.txt";
            var msg = "";
            try
            {
                byte[] bytes = _cainiaoHiLifeTaxService.GetCainiaoHiLifeTax(vm.StartDate, vm.EndDate);

                handle = _downloads.Save(bytes);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "CainiaoHiLifeTaxController.Download 發生錯誤");
                msg = ex.Message;
            }

            return Json(new { fileGuid = handle, fileName = fileName, msg = msg });
        }

        [HttpPost]
        [UserAuthorize(Authority.CainiaoHiLifeTax)]
        public JsonResult Upload(IFormFile file)
        {
            ResponseModel resopnseModel = new ResponseModel();
            try
            {
                string fileType, filePath;
                if (file != null)
                {
                    fileType = Path.GetExtension(file.FileName);
                    if (fileType != ".txt")
                    {
                        resopnseModel.status = Status.error;
                        resopnseModel.msg = "副檔名需為txt";
                    }

                    if (resopnseModel.status != Status.error)
                    {
                        filePath = _storage.SaveUpload(file);
                        resopnseModel = _cainiaoHiLifeTaxService.Upload(filePath, _currentUser.UserId);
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
                Logger.Error(ex, "CainiaoHiLifeTaxController.Upload 發生錯誤");
                resopnseModel.status = Status.error;
                resopnseModel.msg = ex.Message;
            }

            return Json(resopnseModel);
        }


    }
}