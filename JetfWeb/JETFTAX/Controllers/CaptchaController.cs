using Service.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JETFTAX.Controllers
{
    public class CaptchaController : BaseController
    {
        private readonly CaptchaService _captchaService;

        public CaptchaController(CaptchaService captchaService)
        {
            _captchaService = captchaService;
        }

        /// <summary>產生圖形驗證碼並保存本次登入要比對的數字。</summary>
        /// <param name="key">區分不同畫面使用的驗證碼。</param>
        /// <param name="i">重新整理圖片時用來避免瀏覽器快取的參數。</param>
        /// <returns>驗證碼 JPEG 圖片。</returns>
        [AllowAnonymous]
        public ActionResult GetValidateCode(string key, string i = "")
        {
            string code = _captchaService.CreateCode(5);
            TempData["code" + key] = code;
            return File(_captchaService.RenderJpeg(code), "image/jpeg");
        }

    }
}