using Service.Helpers;
using System.Security.Cryptography;
using System.Web.Mvc;

namespace JETFTAX.Controllers
{
    public class CaptchaController : BaseController
    {
        /// <summary>產生圖形驗證碼並保存本次登入要比對的數字。</summary>
        /// <param name="key">區分不同畫面使用的驗證碼。</param>
        /// <param name="i">重新整理圖片時用來避免瀏覽器快取的參數。</param>
        /// <returns>驗證碼 JPEG 圖片。</returns>
        [AllowAnonymous]
        public ActionResult GetValidateCode(string key, string i = "")
        {
            string code = RandomCode(5);
            TempData["code" + key] = code;
            return File(CaptchaRenderer.RenderJpeg(code), "image/jpeg");
        }

        /// <summary>每次刷新都獨立取樣，避免同一時間發出的請求取得相同的亂數序列。</summary>
        /// <param name="length">驗證碼的數字位數。</param>
        private static string RandomCode(int length)
        {
            var digits = new char[length];
            var sample = new byte[1];
            using (var random = RandomNumberGenerator.Create())
            {
                for (int i = 0; i < digits.Length; i++)
                {
                    // 只採用 0 到 249，讓每個數字有相同的出現機率。
                    do
                    {
                        random.GetBytes(sample);
                    } while (sample[0] >= 250);

                    digits[i] = (char)('0' + sample[0] % 10);
                }
            }
            return new string(digits);
        }
    }
}