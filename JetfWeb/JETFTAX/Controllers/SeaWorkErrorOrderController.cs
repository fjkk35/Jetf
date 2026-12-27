using NLog;
using Service.Files;
using JETFTAX.Extensions;
using JETFTAX.Models.SeaWorkErrorOrder;
using JETFTAX.Models.WorkLoad;
using Service.EnumTax;
using Service.Models;
using Service.Services;
using Service.Services.SeaWorkErrorOrder;
using System;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class SeaWorkErrorOrderController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileStorageService _storage;
        private readonly ICurrentUser _currentUser;
        private readonly SeaWorkErrorOrderService _seaWorkErrorOrderService;

        public SeaWorkErrorOrderController(
            SeaWorkErrorOrderService seaWorkErrorOrderService,
            ICurrentUser currentUser,
            FileStorageService storage)
        {
            _storage = storage;
            _currentUser = currentUser;
            _seaWorkErrorOrderService = seaWorkErrorOrderService;
        }

        // GET: SeaWorkErrorOrder
        [UserAuthorize(Authority.SeaWorkErrorOrder)]
        public ActionResult Index()
        {
            SeaWorkErrorOrderViewModel vm = new SeaWorkErrorOrderViewModel();
            vm.DataDate = DateTime.Now.ToString("yyyy-MM-dd");
            return View(vm);
        }

        /// <summary>
        /// 上傳海快錯單袋號，等待非同步 GB353 查詢完成後回傳結果。
        /// </summary>
        /// <param name="file">上傳的 Excel 檔案。</param>
        /// <param name="vm">上傳日期及畫面條件。</param>
        /// <returns>上傳與查詢結果。</returns>
        [UserAuthorize(Authority.SeaWorkErrorOrder)]
        public async Task<ActionResult> Upload(IFormFile file, SeaWorkErrorOrderViewModel vm)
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
                        resopnseModel = await _seaWorkErrorOrderService.UploadAsync(filePath, vm.DataDate, _currentUser.UserId);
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
                Logger.Error(ex, "上傳海快錯單袋號時發生錯誤");
                resopnseModel.status = Status.error;
                resopnseModel.msg = ex.Message;
            }

            return Json(resopnseModel);
        }
    }
}
