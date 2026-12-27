using NLog;
using Service.Files;
using JETFTAX.Extensions;
using JETFTAX.Models.CptTradeVan;
using NPOI.SS.UserModel;
using Service.EnumTax;
using Service.Extensions;
using Service.Models;
using Service.Services;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    [UserAuthorize(Authority.CptTradeVan)]
    public class CptTradeVanController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileDownloadService _downloads;
        private readonly FileStorageService _storage;
        private readonly ICurrentUser _currentUser;
        private readonly CptTradeVanService _cptTradeVanService;

        private readonly DropDownListService _dropDownListService;

        public CptTradeVanController(
            CptTradeVanService cptTradeVanService,
            DropDownListService dropDownListService,
            ICurrentUser currentUser,
            FileDownloadService downloads,
            FileStorageService storage)
        {
            _downloads = downloads;
            _storage = storage;
            _currentUser = currentUser;
            _cptTradeVanService = cptTradeVanService;
            _dropDownListService = dropDownListService;
        }

        // GET: CptTradeVan
        public ActionResult Index()
        {
            CptTradeVanViewModel vm = new CptTradeVanViewModel()
            {
                ddlSourceList = _dropDownListService.GetCptTradeVanEnumList().ToSelectListItems(),
            };
            return View(vm);
        }

        [HttpPost]
        public async Task<JsonResult> Upload(IFormFile file, CptTradeVanViewModel vm)
        {
            string fileType, fileName = "", filePath="", msg = "";
            var handle = string.Empty;
            try
            {
                var cptTradeVans = new List<CptTradeVanEnum>
                { 
                    CptTradeVanEnum.SeaMainNumber,
                    CptTradeVanEnum.SeaReceiveOrderWork,
                    CptTradeVanEnum.ErrorOrderWork,
                    CptTradeVanEnum.DeleteSeaMainNumber
                };

                if (!cptTradeVans.Contains(vm.source))
                {
                    if (file == null)
                    {
                        return Json(new { fileGuid = handle, fileName = fileName, msg = "未選擇檔案" });
                    }

                    fileType = Path.GetExtension(file.FileName);
                    if (fileType != ".xlsx")
                    {
                        return Json(new { fileGuid = handle, fileName = fileName, msg = "副檔名需為xlsx" });
                    }

                    filePath = _storage.SaveUpload(file);
                    fileName = Path.GetFileName(filePath);
                }

                if (cptTradeVans.Contains(vm.source))
                {
                    if (string.IsNullOrEmpty(vm.Data))
                    {
                        return Json(new { status = Status.error, fileGuid = handle, fileName = fileName, msg = "請輸入查詢資料" });
                    }
                }

                //查詢資料
                ResponseModel resopnseModel = await _cptTradeVanService.UploadAsync(filePath, vm.source,vm.Data, _currentUser.UserId);
                msg = resopnseModel.msg;

                if (vm.source != CptTradeVanEnum.DeleteSeaMainNumber && resopnseModel.status == Status.success)
                {
                    IWorkbook workbook = resopnseModel.ReturnObject as IWorkbook;
                    fileName = $"{DateTime.Now.ToString("yyyyMMddHHmmss")}{vm.source.ToDescription()}.xlsx";
                    handle = _downloads.Save(workbook);
                }

                return Json(new 
                    { 
                        status = resopnseModel.status, 
                        fileGuid = handle, 
                        fileName = fileName, 
                        msg = msg 
                    });
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "CptTradeVanController.Upload 發生錯誤");
                return Json(new { status = Status.error, msg = ex.Message });
            }
        }
    }
}