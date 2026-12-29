using NLog;
using Service.EnumTax;
using Service.Models;
using Service.Services.Authority;
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using JETFTAX.Models.Authority;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class AuthorityController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly AuthorityService _authorityService;

        public AuthorityController(AuthorityService authorityService)
        {
            _authorityService = authorityService;
        }

        public ActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// 取得所有權限清單
        /// </summary>
        /// <returns>權限清單 JSON</returns>
        [HttpGet]
        [UserAuthorize(Authority.Authority)]
        public ActionResult GetAuthorities()
        {
            try
            {
                var authorities = _authorityService.GetAuthorities();
                return Json(authorities);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "取得所有權限清單時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 取得單一權限資料
        /// </summary>
        /// <param name="id">權限ID</param>
        /// <returns>權限資料 JSON</returns>
        [HttpGet]
        [UserAuthorize(Authority.Authority)]
        public ActionResult GetAuthority(string id)
        {
            try
            {
                var authority = _authorityService.GetAuthority(id);
                if (authority == null)
                {
                    return Json(new ResponseModel("權限不存在"));
                }
                return Json(authority);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "取得單一權限資料時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 取得權限分類選項
        /// </summary>
        /// <returns>權限分類清單 JSON</returns>
        [HttpGet]
        [UserAuthorize(Authority.Authority)]
        public ActionResult GetPartnerOptions()
        {
            try
            {
                var options = _authorityService.GetPartnerOptions();
                return Json(options);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "取得權限分類選項時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 新增權限
        /// </summary>
        /// <param name="req">新增請求資料</param>
        /// <returns>處理結果 JSON</returns>
        [HttpPost]
        [UserAuthorize(Authority.Authority)]
        public ActionResult Create(SaveAuthorityRequest req)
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

                var result = _authorityService.Create(req.Id, req.Text, req.PartnerId, req.Sort);
                return Json(result);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "新增權限時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 修改權限
        /// </summary>
        /// <param name="req">修改請求資料</param>
        /// <returns>處理結果 JSON</returns>
        [HttpPost]
        [UserAuthorize(Authority.Authority)]
        public ActionResult Update(SaveAuthorityRequest req)
        {
            try
            {
                if (req == null || string.IsNullOrWhiteSpace(req.Id))
                {
                    return Json(new ResponseModel("請求資料不完整，缺少權限ID"));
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

                var result = _authorityService.Update(req.Id, req.Text, req.PartnerId, req.Sort);
                return Json(result);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "修改權限時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }
    }
}