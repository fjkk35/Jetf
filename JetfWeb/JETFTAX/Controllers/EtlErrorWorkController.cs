using NLog;
using Service.Files;
using JETFTAX.Extensions;
using JETFTAX.Models.WorkLoad;
using NPOI.SS.UserModel;
using Service.EnumTax;
using Service.Models;
using Service.Services;
using Service.Services.EtlErrorWork;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class EtlErrorWorkController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly FileDownloadService _downloads;
        private readonly EtlErrorWorkService _etlErrorWorkService;
        private readonly DropDownListService _dropDownListService;

        public EtlErrorWorkController(
            EtlErrorWorkService etlErrorWorkService,
            DropDownListService dropDownListService,
            FileDownloadService downloads)
        {
            _downloads = downloads;
            _etlErrorWorkService = etlErrorWorkService;
            _dropDownListService = dropDownListService;
        }

        // GET: EtlErrorWork
        [UserAuthorize(Authority.DownloadEtlErrorReport)]
        public ActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// 取得客戶群組列表
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        [UserAuthorize(Authority.DownloadEtlErrorReport)]
        public JsonResult GetCustomerGroupList()
        {
            try
            {
                var groupList = _etlErrorWorkService.GetCustomerGroupList();
                return Json(groupList);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "取得客戶群組列表時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 取得客戶群組明細
        /// </summary>
        /// <param name="groupId"></param>
        /// <returns></returns>
        [HttpGet]
        [UserAuthorize(Authority.DownloadEtlErrorReport)]
        public JsonResult GetCustomerGroupDetail(int groupId)
        {
            try
            {
                var custCodes = _etlErrorWorkService.GetCustomerGroupDetail(groupId);
                return Json(custCodes);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "取得客戶群組明細時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 取得所有客戶群組明細 (一次撈完)
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        [UserAuthorize(Authority.DownloadEtlErrorReport)]
        public JsonResult GetAllCustomerGroupDetails()
        {
            try
            {
                var allDetails = _etlErrorWorkService.GetAllCustomerGroupDetails();
                return Json(allDetails);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "取得所有客戶群組明細時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 取得客戶列表
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        [UserAuthorize(Authority.DownloadEtlErrorReport)]
        public JsonResult GetCustomerList()
        {
            try
            {
                var customerList = _dropDownListService.GetAirCustomerList().ToSelectListItems();

                customerList.Add(new SelectListItem()
                {
                    Value = "無客戶",
                    Text = "無客戶"
                });

                return Json(customerList);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "取得客戶列表時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 空快錯單作業-下載Excel
        /// </summary>
        /// <param name="sDate"></param>
        /// <param name="eDate"></param>
        /// <param name="custNames"></param>
        /// <returns></returns>
        [HttpPost]
        [UserAuthorize(Authority.DownloadEtlErrorReport)]
        public JsonResult DownloadExcel(string sDate, string eDate, List<string> custNames)
        {
            string fileName = "";
            var handle = string.Empty;
            string msg = "";
            IWorkbook workbook;
            try
            {
                workbook = _etlErrorWorkService.GenerateEtlErrorWorkWorkbookMultiple(custNames, sDate, eDate);

                if (workbook.NumberOfSheets == 0)
                {
                    workbook.CreateSheet("工作表1");
                }
                
                fileName = $"{sDate}~{eDate}-空快錯單作業.xlsx";
                handle = _downloads.Save(workbook);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "空快錯單作業-下載Excel時發生錯誤");
                msg = ex.Message;
            }

            return Json(new { fileGuid = handle, fileName = fileName, msg = msg });
        }
    }
}