using Service.Files;
using JETFTAX.Extensions;
using JETFTAX.Models.CptStatusReport;
using JETFTAX.Models.CptTradeVan;
using NPOI.SS.Formula.Functions;
using NPOI.SS.UserModel;
using Service.EnumTax;
using Service.Extensions;
using Service.Models;
using Service.Services.CptStatusReport;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace JETFTAX.Controllers
{
    public class CptStatusReportController : Controller
    {
        private readonly FileDownloadService _downloads;
        private readonly CptStatusReportService _cptStatusReportService;

        public CptStatusReportController(CptStatusReportService cptStatusReportService, FileDownloadService downloads)
        {
            _downloads = downloads;
            _cptStatusReportService = cptStatusReportService;
        }

        // GET: CptStatusReport
        public ActionResult Index()
        {
            var vm = new CptStatusReportViewModel()
            {
                DataTypeList = EnumHelper.GetOptions<DataTypeEnum>().ToSelectListItems(),
                CptStatusList = EnumHelper.GetOptions<CptStatusEnum>().ToSelectListItems(),
                StartDate = DateTime.Now.ToString("yyyy-MM-dd"),
                EndDate = DateTime.Now.ToString("yyyy-MM-dd"),
            };

            return View(vm);
        }

        public ActionResult GetExcel(CptStatusReportViewModel vm)
        {
            string fileName = $"{vm.StartDate}～{vm.EndDate}-{vm.DataType.ToDescription()}主號查詢明細.xlsx";
            string msg = "";
            var result = _cptStatusReportService.GetExecl(vm.DataType,vm.CptStatus, vm.StartDate, vm.EndDate);

            if (result.status == Status.error)
            {
                return new JsonResult()
                {
                    Data = new { msg = result.msg }
                };
            }

            var workbook = result.ReturnObject as IWorkbook;
            var handle = _downloads.Save(workbook);

            return new JsonResult()
            {
                Data = new { fileGuid = handle, fileName = fileName, msg = msg }
            };

        }
    }
}