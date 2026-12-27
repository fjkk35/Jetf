using NLog;
using Service.EnumTax;
using Service.Models;
using Service.Services;
using Service.Services.TaxPortalCustomerService;
using Service.Services.TaxPortalCustomerService.Domain;
using System;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class TaxPortalCustomerController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly ICurrentUser _currentUser;
        private readonly TaxPortalCustomerService _taxPortalCustomerService;

        public TaxPortalCustomerController(TaxPortalCustomerService taxPortalCustomerService, ICurrentUser currentUser)
        {
            _currentUser = currentUser;
            _taxPortalCustomerService = taxPortalCustomerService;
        }

        [UserAuthorize(Authority.TaxPortalCustomer)]
        public ActionResult Index()
        {
            return View();
        }

        [HttpGet]
        [UserAuthorize(Authority.TaxPortalCustomer)]
        public JsonResult GetCustomerGroups()
        {
            try
            {
                var result = _taxPortalCustomerService.GetCustomerGroups();
                return Json(result);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "TaxPortalCustomerController.GetCustomerGroups 發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        [HttpGet]
        [UserAuthorize(Authority.TaxPortalCustomer)]
        public JsonResult QueryUsers(TaxPortalUserQueryRequest request)
        {
            try
            {
                var result = _taxPortalCustomerService.QueryUsers(request);
                return Json(result);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "TaxPortalCustomerController.QueryUsers 發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        [HttpGet]
        [UserAuthorize(Authority.TaxPortalCustomer)]
        public JsonResult GetUserDetail(int id)
        {
            try
            {
                var result = _taxPortalCustomerService.GetUserDetail(id);
                return Json(result);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "TaxPortalCustomerController.GetUserDetail 發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        [HttpPost]
        [UserAuthorize(Authority.TaxPortalCustomer)]
        public JsonResult GeneratePassword()
        {
            try
            {
                var result = _taxPortalCustomerService.GeneratePassword();
                return Json(result);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "TaxPortalCustomerController.GeneratePassword 發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        [HttpPost]
        [UserAuthorize(Authority.TaxPortalCustomer)]
        public JsonResult CreateUser(TaxPortalUserCreateRequest request)
        {
            try
            {
                string createOpe = _currentUser.UserId;
                var result = _taxPortalCustomerService.CreateUser(request, createOpe);
                return Json(result);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "TaxPortalCustomerController.CreateUser 發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        [HttpPost]
        [UserAuthorize(Authority.TaxPortalCustomer)]
        public JsonResult UpdateUser(TaxPortalUserUpdateRequest request)
        {
            try
            {
                string createOpe = _currentUser.UserId;
                var result = _taxPortalCustomerService.UpdateUser(request, createOpe);
                return Json(result);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "TaxPortalCustomerController.UpdateUser 發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }
    }
}
