using NLog;
using Service.Files;
using JETFTAX.Extensions;
using JETFTAX.Models.CainiaoFamilyTax;
using JETFTAX.Models.SevenElevenEtlTax;
using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using Service.EnumTax;
using Service.Extensions;
using Service.Models;
using Service.Models.CptTradeVan;
using Service.Services;
using Service.Services.CainiaoFamilyTax;
using Service.Services.CainiaoHiLifeTax;
using Service.Services.SevenElevenEtlTaxTax;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class SevenElevenEtlTaxController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileDownloadService _downloads;
        private readonly FileStorageService _storage;
        private readonly ICurrentUser _currentUser;
        private readonly SevenElevenEtlTaxService _sevenElevenEtlTaxTaxService;

        public SevenElevenEtlTaxController(
            SevenElevenEtlTaxService sevenElevenEtlTaxTaxService,
            ICurrentUser currentUser,
            FileDownloadService downloads,
            FileStorageService storage)
        {
            _downloads = downloads;
            _storage = storage;
            _currentUser = currentUser;
            _sevenElevenEtlTaxTaxService = sevenElevenEtlTaxTaxService;
        }

        [UserAuthorize(Authority.SevenElevenEtlTax)]
        public ActionResult Index()
        {
            SevenElevenEtlTaxViewModel vm = new SevenElevenEtlTaxViewModel();
            List<SelectListItem> dateTimeList = new List<SelectListItem>();
            dateTimeList.Add(new SelectListItem() { Text = "前一天22:00-當日08:00", Value = "1" });
            dateTimeList.Add(new SelectListItem() { Text = "當日08:00-當日16:00", Value = "2" });
            dateTimeList.Add(new SelectListItem() { Text = "當日21:00-當日22:00", Value = "3" });
            vm.DateTimeList = dateTimeList;

            vm.StartDate = $"{DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd")} 22:00:00";
            vm.EndDate = $"{DateTime.Now.ToString("yyyy-MM-dd")} 08:00:00";

            vm.CustomerList = EnumHelper.GetOptions<EtlSevenElevenTax>().ToSelectListItems();

            return View(vm);
        }

        [HttpPost]
        [UserAuthorize(Authority.SevenElevenEtlTax)]
        public ActionResult Download(SevenElevenEtlTaxViewModel vm)
        {
            var handle = string.Empty;
            string fileName;

            switch (vm.Customer)
            {
                case EtlSevenElevenTax.Sagawa:
                    fileName = $"{vm.Customer.ToDescription()}{DateTime.Now.ToString("yyyyMMddHHmmss")}.txt";
                    break;
                case EtlSevenElevenTax.Cainiao:
                    fileName = $"{vm.Customer.ToDescription()}{DateTime.Now.ToString("yyyyMMddHHmmss")}.xlsx";
                    break;
                default:
                    fileName = $"{vm.Customer.ToDescription()}{DateTime.Now.ToString("yyyyMMddHHmmss")}.txt";
                    break;
            }

            var msg = "";
            try
            {
                var bytes = _sevenElevenEtlTaxTaxService.GetSevenElevenTax(vm.StartDate, vm.EndDate, vm.Customer);

                handle = _downloads.Save(bytes);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "SevenElevenEtlTaxController.Download 發生錯誤");
                msg = ex.Message;
            }

            return Json(new { fileGuid = handle, fileName = fileName, msg = msg });
        }

        [HttpPost]
        [UserAuthorize(Authority.SevenElevenEtlTax)]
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
                        resopnseModel = _sevenElevenEtlTaxTaxService.Upload(filePath, _currentUser.UserId);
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
                Logger.Error(ex, "SevenElevenEtlTaxController.Upload 發生錯誤");
                resopnseModel.status = Status.error;
                resopnseModel.msg = ex.Message;
            }

            return Json(resopnseModel);
        }



    }
}