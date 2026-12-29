using Microsoft.AspNetCore.Mvc;
using NLog;
using Service.EnumTax;
using Service.Models;
using Service.Services.CustomerFreightPrice;
using Service.Services.CustomerFreightPrice.Domain;
using System;
using static JETFTAX.Controllers.AccountController;

namespace JETFTAX.Controllers
{
    /// <summary>
    /// 客戶運價建檔(應收費用)
    /// </summary>
    public sealed class CustomerFreightPriceController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly CustomerFreightPriceService _service;

        /// <summary>
        /// 建立客戶運價建檔控制器。
        /// </summary>
        /// <param name="service">客戶運價服務。</param>
        public CustomerFreightPriceController(CustomerFreightPriceService service)
        {
            _service = service;
        }

        /// <summary>
        /// 顯示客戶運價建檔頁面。
        /// </summary>
        [UserAuthorize(Authority.CustomerFreightPrice)]
        public ActionResult Index()
        {
            return View();
        }

        /// <summary>
        /// 取得客戶、供應商、作業類型等下拉選項。
        /// </summary>
        [HttpGet]
        [UserAuthorize(Authority.CustomerFreightPrice)]
        public JsonResult GetOptions()
        {
            try
            {
                return Json(new ResponseModel(_service.GetOptions()));
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "取得客戶運價下拉選項時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 查詢客戶運價。
        /// </summary>
        /// <param name="request">查詢條件。</param>
        [HttpPost]
        [UserAuthorize(Authority.CustomerFreightPrice)]
        public JsonResult Search(CustomerFreightPriceQueryRequest request)
        {
            try
            {
                return Json(new ResponseModel(_service.Search(request)));
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "查詢客戶運價時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 取得一筆客戶運價，供修改視窗使用。
        /// </summary>
        /// <param name="id">客戶運價識別碼。</param>
        [HttpGet]
        [UserAuthorize(Authority.CustomerFreightPrice)]
        public JsonResult GetDetail(int id)
        {
            try
            {
                return Json(new ResponseModel(_service.GetDetail(id)));
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "取得客戶運價資料時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 新增或修改客戶運價。
        /// </summary>
        /// <param name="request">客戶運價資料。</param>
        [HttpPost]
        [UserAuthorize(Authority.CustomerFreightPrice)]
        public JsonResult Save(CustomerFreightPriceSaveRequest request)
        {
            try
            {
                _service.Save(request);
                return Json(new ResponseModel { msg = request.Id.HasValue ? "修改成功" : "新增成功" });
            }
            catch (ArgumentException ex)
            {
                // 輸入內容檢查未通過，訊息直接顯示給使用者，不寫入錯誤紀錄。
                return Json(new ResponseModel(ex.Message));
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "新增或修改客戶運價時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 刪除客戶運價與全部明細。
        /// </summary>
        /// <param name="id">客戶運價識別碼。</param>
        [HttpPost]
        [UserAuthorize(Authority.CustomerFreightPrice)]
        public JsonResult Delete(int id)
        {
            try
            {
                _service.Delete(id);
                return Json(new ResponseModel { msg = "刪除成功" });
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "刪除客戶運價時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 取得客戶全部的作業服務費。
        /// </summary>
        /// <param name="custType">客戶類型。</param>
        /// <param name="custCode">客戶代號。</param>
        [HttpGet]
        [UserAuthorize(Authority.CustomerFreightPrice)]
        public JsonResult GetServiceFees(string custType, string custCode)
        {
            try
            {
                return Json(new ResponseModel(_service.GetServiceFees(custType, custCode)));
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "取得客戶作業服務費時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 新增或修改作業服務費。
        /// </summary>
        /// <param name="request">作業服務費資料。</param>
        [HttpPost]
        [UserAuthorize(Authority.CustomerFreightPrice)]
        public JsonResult SaveServiceFee(CustomerServiceFeeSaveRequest request)
        {
            try
            {
                _service.SaveServiceFee(request);
                return Json(new ResponseModel { msg = request.Id.HasValue ? "修改成功" : "新增成功" });
            }
            catch (ArgumentException ex)
            {
                // 輸入內容檢查未通過，訊息直接顯示給使用者，不寫入錯誤紀錄。
                return Json(new ResponseModel(ex.Message));
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "新增或修改作業服務費時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 刪除作業服務費。
        /// </summary>
        /// <param name="id">作業服務費識別碼。</param>
        [HttpPost]
        [UserAuthorize(Authority.CustomerFreightPrice)]
        public JsonResult DeleteServiceFee(int id)
        {
            try
            {
                _service.DeleteServiceFee(id);
                return Json(new ResponseModel { msg = "刪除成功" });
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "刪除作業服務費時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 取得客戶全部的代收手續費。
        /// </summary>
        /// <param name="custType">客戶類型。</param>
        /// <param name="custCode">客戶代號。</param>
        [HttpGet]
        [UserAuthorize(Authority.CustomerFreightPrice)]
        public JsonResult GetCodFees(string custType, string custCode)
        {
            try
            {
                return Json(new ResponseModel(_service.GetCodFees(custType, custCode)));
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "取得客戶代收手續費時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 新增或修改代收手續費。
        /// </summary>
        /// <param name="request">代收手續費資料。</param>
        [HttpPost]
        [UserAuthorize(Authority.CustomerFreightPrice)]
        public JsonResult SaveCodFee(CustomerCodFeeSaveRequest request)
        {
            try
            {
                _service.SaveCodFee(request);
                return Json(new ResponseModel { msg = request.Id.HasValue ? "修改成功" : "新增成功" });
            }
            catch (ArgumentException ex)
            {
                // 輸入內容檢查未通過，訊息直接顯示給使用者，不寫入錯誤紀錄。
                return Json(new ResponseModel(ex.Message));
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "新增或修改代收手續費時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 刪除代收手續費。
        /// </summary>
        /// <param name="id">代收手續費識別碼。</param>
        [HttpPost]
        [UserAuthorize(Authority.CustomerFreightPrice)]
        public JsonResult DeleteCodFee(int id)
        {
            try
            {
                _service.DeleteCodFee(id);
                return Json(new ResponseModel { msg = "刪除成功" });
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "刪除代收手續費時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 取得客戶全部的櫃務費。
        /// </summary>
        /// <param name="custType">客戶類型。</param>
        /// <param name="custCode">客戶代號。</param>
        [HttpGet]
        [UserAuthorize(Authority.CustomerFreightPrice)]
        public JsonResult GetContainerFees(string custType, string custCode)
        {
            try
            {
                return Json(new ResponseModel(_service.GetContainerFees(custType, custCode)));
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "取得客戶櫃務費時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 新增或修改櫃務費。
        /// </summary>
        /// <param name="request">櫃務費資料。</param>
        [HttpPost]
        [UserAuthorize(Authority.CustomerFreightPrice)]
        public JsonResult SaveContainerFee(CustomerContainerFeeSaveRequest request)
        {
            try
            {
                _service.SaveContainerFee(request);
                return Json(new ResponseModel { msg = request.Id.HasValue ? "修改成功" : "新增成功" });
            }
            catch (ArgumentException ex)
            {
                // 輸入內容檢查未通過，訊息直接顯示給使用者，不寫入錯誤紀錄。
                return Json(new ResponseModel(ex.Message));
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "新增或修改櫃務費時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 刪除櫃務費。
        /// </summary>
        /// <param name="id">櫃務費識別碼。</param>
        [HttpPost]
        [UserAuthorize(Authority.CustomerFreightPrice)]
        public JsonResult DeleteContainerFee(int id)
        {
            try
            {
                _service.DeleteContainerFee(id);
                return Json(new ResponseModel { msg = "刪除成功" });
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "刪除櫃務費時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 取得客戶可以複製的運價與費用。
        /// </summary>
        /// <param name="custType">客戶類型。</param>
        /// <param name="custCode">客戶代號。</param>
        [HttpGet]
        [UserAuthorize(Authority.CustomerFreightPrice)]
        public JsonResult GetCopySource(string custType, string custCode)
        {
            try
            {
                return Json(new ResponseModel(_service.GetCopySource(custType, custCode)));
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "取得可複製的客戶運價時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }

        /// <summary>
        /// 將選擇的運價與費用複製給其他客戶。
        /// </summary>
        /// <param name="request">要複製的資料與客戶。</param>
        [HttpPost]
        [UserAuthorize(Authority.CustomerFreightPrice)]
        public JsonResult CopyToCustomers(CustomerCopyRequest request)
        {
            try
            {
                return Json(new ResponseModel(_service.CopyToCustomers(request)));
            }
            catch (ArgumentException ex)
            {
                // 輸入內容檢查未通過，訊息直接顯示給使用者，不寫入錯誤紀錄。
                return Json(new ResponseModel(ex.Message));
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "複製客戶運價時發生錯誤");
                return Json(new ResponseModel(ex.Message));
            }
        }
    }
}
