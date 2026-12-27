using NLog;
using JETFTAX.Models.UserMaster;
using Service.EnumTax;
using Service.Models;
using Service.Services.UserMaster;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using JETFTAX.Extensions;
using static JETFTAX.Controllers.AccountController;
using Service.Extensions;

namespace JETFTAX.Controllers
{
    public class UserMasterController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly UserMasterService _userMasterService;

        public UserMasterController(UserMasterService userMasterService)
        {
            _userMasterService = userMasterService;
        }

        [UserAuthorize(Authority.UserMaster)]
        public ActionResult Index()
        {
            return View(_userMasterService.GetPdtDataTypeOptions());
        }

        /// <summary>
        /// 取得所有會員清單
        /// </summary>
        /// <returns>會員清單 JSON</returns>
        [HttpGet]
        [UserAuthorize(Authority.UserMaster)]
        public ActionResult GetUsers(string userId = null, string userName = null, string userStatus = null, int? authorityGroupId = null)
        {
            try
            {
                var users = _userMasterService.GetUsers(userId, userName, userStatus, authorityGroupId);
                return Json(users);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "取得所有會員清單時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 取得單一會員資料
        /// </summary>
        /// <param name="userId">會員ID</param>
        /// <returns>會員資料 JSON</returns>
        [HttpGet]
        [UserAuthorize(Authority.UserMaster)]
        public ActionResult GetUser(string userId)
        {
            try
            {
                var user = _userMasterService.GetUser(userId);
                if (user == null)
                {
                    return Json(new ResponseModel("會員不存在"));
                }
                return Json(user);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "取得單一會員資料時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 取得權限群組選項
        /// </summary>
        /// <returns>權限群組選項清單 JSON</returns>
        [HttpGet]
        [UserAuthorize(Authority.UserMaster)]
        public ActionResult GetAuthorityGroupOptions()
        {
            try
            {
                var options = _userMasterService.GetAuthorityGroupOptions();
                return Json(options);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "取得權限群組選項時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 新增會員
        /// </summary>
        /// <param name="req">新增請求資料</param>
        /// <returns>處理結果 JSON</returns>
        [HttpPost]
        [UserAuthorize(Authority.UserMaster)]
        public ActionResult Create(SaveUserRequest req)
        {
            try
            {
                if (req == null)
                {
                    return Json(new ResponseModel("請求資料不能為空"));
                }

                // 新增時密碼為必填
                if (string.IsNullOrWhiteSpace(req.Password))
                {
                    return Json(new ResponseModel("請輸入密碼"));
                }

                // 使用 ModelState 驗證
                if (!ModelState.IsValid)
                {
                    var errors = ModelState
                        .Where(x => x.Value.Errors.Count > 0)
                        .Select(x => x.Value.Errors.First().ErrorMessage)
                        .FirstOrDefault();
                    return Json(new ResponseModel(errors ?? "資料驗證失敗"));
                }

                var result = _userMasterService.Create(
                    req.UserId,
                    req.UserName,
                    req.Password,
                    req.UserStatus,
                    req.AuthorityGroupIds,
                    req.PdtDataType);

                return Json(result);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "新增會員時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 修改會員
        /// </summary>
        /// <param name="req">修改請求資料</param>
        /// <returns>處理結果 JSON</returns>
        [HttpPost]
        [UserAuthorize(Authority.UserMaster)]
        public ActionResult Update(SaveUserRequest req)
        {
            try
            {
                if (req == null || string.IsNullOrWhiteSpace(req.UserId))
                {
                    return Json(new ResponseModel("請求資料不完整，缺少會員ID"));
                }

                // 使用 ModelState 驗證（密碼在修改時為選填）
                var tempPassword = req.Password; // 暫存密碼
                if (string.IsNullOrWhiteSpace(req.Password))
                {
                    req.Password = "temp"; // 臨時設置以通過驗證
                }

                if (!ModelState.IsValid)
                {
                    var errors = ModelState
                        .Where(x => x.Value.Errors.Count > 0 && x.Key != "Password") // 排除密碼驗證
                        .Select(x => x.Value.Errors.First().ErrorMessage)
                        .FirstOrDefault();
                    
                    if (!string.IsNullOrEmpty(errors))
                    {
                        return Json(new ResponseModel(errors));
                    }
                }

                req.Password = tempPassword; // 還原密碼

                var result = _userMasterService.Update(
                    req.UserId,
                    req.UserName,
                    req.UserStatus,
                    req.AuthorityGroupIds,
                    req.Password,
                    req.PdtDataType);

                return Json(result);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "修改會員時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }
    }
}
