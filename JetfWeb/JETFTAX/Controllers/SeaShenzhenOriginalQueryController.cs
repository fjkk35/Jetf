using Service.EnumTax;
using Service.Extensions;
using Service.Services.SeaShenzhenOriginal;
using Service.Services.SeaShenzhenOriginal.Domain;
using System;
using System.Linq;
using System.Web.Mvc;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    /// <summary>
    /// 新遞託運資料查詢控制器。
    /// </summary>
    public class SeaShenzhenOriginalQueryController : Controller
    {
        private readonly SeaShenzhenOriginalService _seaShenzhenOriginalService;

        public SeaShenzhenOriginalQueryController(SeaShenzhenOriginalService seaShenzhenOriginalService)
        {
            _seaShenzhenOriginalService = seaShenzhenOriginalService;
        }

        [UserAuthorize(Authority.SeaShenzhenOriginalQuery)]
        public ActionResult Index()
        {
            return View();
        }

        [HttpPost]
        [UserAuthorize(Authority.SeaShenzhenOriginalQuery)]
        public JsonResult SearchData(SeaShenzhenOriginalQueryRequest request)
        {
            try
            {
                var result = _seaShenzhenOriginalService.GetData(request);

                return Json(new
                {
                    Data = result.Data,
                    TotalCount = result.TotalCount
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    error = ex.Message
                }, JsonRequestBehavior.AllowGet);
            }
        }

        /// <summary>
        /// 取得託運資料傳送新竹物流的紀錄。
        /// </summary>
        [HttpGet]
        [UserAuthorize(Authority.SeaShenzhenOriginalQuery)]
        public JsonResult GetHctSendLogs(int id)
        {
            try
            {
                return Json(new
                {
                    Data = _seaShenzhenOriginalService.GetHctSendLogs(id)
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    error = ex.Message
                }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpGet]
        [UserAuthorize(Authority.SeaShenzhenOriginalQuery)]
        public JsonResult GetTaxPaymentOptions()
        {
            var list = new[]
            {
                new { Value = string.Empty, Text = "全部" }
            };

            return Json(list.Concat(Enum.GetValues(typeof(ShenzhenTaxPayment))
                .Cast<ShenzhenTaxPayment>()
                .Select(item => new
                {
                    Value = item.ToString(),
                    Text = item + "-" + item.ToDescription()
                })), JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        [UserAuthorize(Authority.SeaShenzhenOriginalQuery)]
        public JsonResult GetDataTypeOptions()
        {
            var list = new[]
            {
                new { Value = string.Empty, Text = "全部" }
            };

            return Json(list.Concat(Enum.GetValues(typeof(SeaShenzhenTaxDataType))
                .Cast<SeaShenzhenTaxDataType>()
                .Select(item => new
                {
                    Value = item.ToString(),
                    Text = item.ToDescription()
                })), JsonRequestBehavior.AllowGet);
        }

        /// <summary>
        /// 取得傳送新竹物流狀態選項。
        /// </summary>
        [HttpGet]
        [UserAuthorize(Authority.SeaShenzhenOriginalQuery)]
        public JsonResult GetHctSendStatusOptions()
        {
            var list = new[]
            {
                new { Value = string.Empty, Text = "全部" }
            };

            return Json(list.Concat(Enum.GetValues(typeof(SeaShenzhenHctSendStatus))
                .Cast<SeaShenzhenHctSendStatus>()
                .Select(item => new
                {
                    Value = item.ToString(),
                    Text = item.ToDescription()
                })), JsonRequestBehavior.AllowGet);
        }
    }
}
