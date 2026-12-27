using NLog;
using JETFTAX.Extensions;
using Service.EnumTax;
using Service.Models;
using Service.Services;
using Service.Services.Customer.Domain;
using System;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class CustomerController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly ICurrentUser _currentUser;
        private readonly CustomerService _customerService;

        public CustomerController(CustomerService customerService, ICurrentUser currentUser)
        {
            _currentUser = currentUser;
            _customerService = customerService;
        }

        /// <summary>
        /// 客戶查詢
        /// </summary>
        /// <returns></returns>
        //[UserAuthorize("1","2")]
        [UserAuthorize(Authority.SearchCustomer)]
        public ActionResult SearchCustomer()
        {
            return View();
        }

        [HttpGet]
        [UserAuthorize(Authority.SearchCustomer)]
        public JsonResult GetFormOptions()
        {
            try
            {
                var result = _customerService.GetFormOptions();
                return Json(result);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "CustomerController.GetFormOptions 發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        [HttpGet]
        [UserAuthorize(Authority.SearchCustomer)]
        public JsonResult GetCustomerOptions(string tranType)
        {
            try
            {
                var result = _customerService.GetCustomerOptions(tranType);
                return Json(result);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "CustomerController.GetCustomerOptions 發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        [HttpPost]
        [UserAuthorize(Authority.SearchCustomer)]
        public JsonResult QueryCustomers(CustomerQueryRequest request)
        {
            try
            {
                var result = _customerService.QueryCustomers(request);
                return Json(result);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "CustomerController.QueryCustomers 發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        [HttpPost]
        [UserAuthorize(Authority.SearchCustomer)]
        public ActionResult ExportExcel(CustomerQueryRequest request)
        {
            try
            {
                var fileBytes = _customerService.ExportExcel(request);
                string fileName = $"客戶查詢_{DateTime.Now:yyyyMMddHHmmss}.xlsx";
                return fileBytes.ExcelDownload(fileName);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "CustomerController.ExportExcel 發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        [HttpGet]
        [UserAuthorize(Authority.SearchCustomer)]
        public JsonResult GetCustomerDetail(int id)
        {
            try
            {
                var result = _customerService.GetCustomerDetail(id);
                if (result == null)
                {
                    return Json(new ResponseModel("查無客戶資料"));
                }

                return Json(result);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "CustomerController.GetCustomerDetail 發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        [HttpPost]
        [UserAuthorize(Authority.SearchCustomer)]
        public JsonResult SaveCustomer(CustomerUpsertModel request)
        {
            try
            {
                string userId = _currentUser.UserId;
                var result = _customerService.SaveCustomer(request, userId);
                return Json(result);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "CustomerController.SaveCustomer 發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }
    }
}
