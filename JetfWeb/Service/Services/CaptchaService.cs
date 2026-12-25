using Service.Helpers;
using System.Security.Cryptography;

namespace Service.Services
{
    /// <summary>登入頁驗證碼的產生與繪製。</summary>
    public class CaptchaService
    {
        /// <summary>產生數字驗證碼；每次都獨立取樣，避免同一時間發出的請求取得相同的亂數序列。</summary>
        /// <param name="length">驗證碼的數字位數。</param>
        /// <returns>驗證碼。</returns>
        public string CreateCode(int length)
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

        /// <summary>將驗證碼繪製成 JPEG 圖片。</summary>
        /// <param name="code">驗證碼。</param>
        /// <returns>圖片內容。</returns>
        public byte[] RenderJpeg(string code) => CaptchaRenderer.RenderJpeg(code);
    }
}
