using Service.EnumTax;
using Service.Services.SeaTaxCheck;
using System;
using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    public class SeaTaxCheckController : BaseController
    {
        private readonly SeaTaxCheckService _seaTaxCheckService;

        /// <summary>
        /// 初始化海運稅金檢核控制器。
        /// </summary>
        /// <param name="seaTaxCheckService">海運稅金檢核服務。</param>
        public SeaTaxCheckController(SeaTaxCheckService seaTaxCheckService)
        {
            _seaTaxCheckService = seaTaxCheckService;
        }

        /// <summary>
        /// 顯示海運稅金檢核頁面。
        /// </summary>
        /// <returns>海運稅金檢核頁面。</returns>
        [UserAuthorize(Authority.SeaTaxCheck)]
        public ActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// 查詢指定日期各作業區的最新執行時間。
        /// </summary>
        /// <param name="date">查詢日期，格式為 yyyy-MM-dd。</param>
        /// <returns>包含檢核結果或日期驗證訊息的 JSON 回應。</returns>
        [HttpPost]
        [UserAuthorize(Authority.SeaTaxCheck)]
        public ActionResult Search(string date)
        {
            if (!DateTime.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var selectedDate))
            {
                return Json(new { message = "請選擇有效日期。" });
            }

            return Json(new { rows = _seaTaxCheckService.Search(selectedDate) });
        }
    }
}
