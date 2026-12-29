using NLog;
using JETFTAX.Models.AuthorityGroup;
using Newtonsoft.Json;
using Service.EnumTax;
using Service.Models;
using Service.Services.AuthorityGroup;
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class AuthorityGroupController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly AuthorityGroupService _authorityGroupService;

        public AuthorityGroupController(AuthorityGroupService authorityGroupService) 
        {
            _authorityGroupService = authorityGroupService;
        }

        // GET: AuthorityGroup
        [UserAuthorize(Authority.AuthorityGroup)]
        public ActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// 取得所有權限清單
        /// </summary>
        /// <returns>權限清單 JSON</returns>
        [HttpGet]
        [UserAuthorize(Authority.AuthorityGroup)]
        public ActionResult GetAuthorities()
        {
            try
            {
                var authorities = _authorityGroupService.GetAuthorities();
                return Json(authorities);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "取得所有權限清單時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 取得所有權限群組清單
        /// </summary>
        /// <returns>群組清單 JSON</returns>
        [HttpGet]
        [UserAuthorize(Authority.AuthorityGroup)]
        public ActionResult GetGroups()
        {
            try
            {
                var groups = _authorityGroupService.GetGroups();
                return Json(groups);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "取得所有權限群組清單時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 取得單一權限群組資料
        /// </summary>
        /// <param name="id">群組ID</param>
        /// <returns>群組資料 JSON</returns>
        [HttpGet]
        [UserAuthorize(Authority.AuthorityGroup)]
        public ActionResult GetGroup(int id)
        {
            try
            {
                var group = _authorityGroupService.GetGroup(id);
                return Json(group);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "取得單一權限群組資料時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 新增權限群組
        /// </summary>
        /// <param name="req">新增請求資料</param>
        /// <returns>處理結果 JSON</returns>
        [HttpPost]
        [UserAuthorize(Authority.AuthorityGroup)]
        public ActionResult Create(SaveGroupRequest req)
        {
            try
            {
                if (req == null)
                {
                    return Json(new ResponseModel("請求資料不能為空"));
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

                var result = _authorityGroupService.Create(
                    req.GroupName, 
                    req.Memo, 
                    req.AuthorityIds ?? new List<string>());

                return Json(result);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "新增權限群組時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 修改權限群組
        /// </summary>
        /// <param name="req">修改請求資料</param>
        /// <returns>處理結果 JSON</returns>
        [HttpPost]
        [UserAuthorize(Authority.AuthorityGroup)]
        public ActionResult Update(SaveGroupRequest req)
        {
            try
            {
                if (req == null || !req.Id.HasValue)
                {
                    return Json(new ResponseModel("請求資料不完整，缺少群組ID"));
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

                var result = _authorityGroupService.Update(
                    req.Id.Value, 
                    req.GroupName, 
                    req.Memo, 
                    req.AuthorityIds ?? new List<string>());

                return Json(result);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "修改權限群組時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 刪除權限群組
        /// </summary>
        /// <param name="id">群組ID</param>
        /// <returns>處理結果 JSON</returns>
        [HttpPost]
        [UserAuthorize(Authority.AuthorityGroup)]
        public ActionResult Delete(int id)
        {
            try
            {
                var result = _authorityGroupService.Delete(id);
                return Json(result);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "刪除權限群組時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }
    }
}