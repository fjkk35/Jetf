using SkiaSharp;
using System.Security.Cryptography;

namespace Service.Helpers
{
    /// <summary>繪製登入頁使用的圖形驗證碼，與 MVC 的驗證流程分開。</summary>
    public static class CaptchaRenderer
    {
        private const int Width = 100;
        private const int Height = 40;

        /// <summary>將驗證碼置中繪製為白底藍字的 JPEG，並加上十條紅色干擾線。</summary>
        /// <param name="code">登入頁產生的五位數驗證碼，保留開頭的零。</param>
        /// <returns>可直接作為 HTTP 回應內容的 JPEG 位元組。</returns>
        public static byte[] RenderJpeg(string code)
        {
            using (var bitmap = new SKBitmap(Width, Height))
            using (var canvas = new SKCanvas(bitmap))
            using (var typeface = SKTypeface.FromFamilyName("Microsoft JhengHei"))
            using (var font = new SKFont(typeface, 24))
            using (var paint = new SKPaint { Color = SKColors.Blue, IsAntialias = true })
            {
                canvas.Clear(SKColors.White);
                font.MeasureText(code, out var bounds);
                canvas.DrawText(code, Width / 2f - bounds.MidX, Height / 2f - bounds.MidY,
                    SKTextAlign.Left, font, paint);

                DrawInterferenceLines(canvas, paint);

                using (var image = SKImage.FromBitmap(bitmap))
                using (var jpeg = image.Encode(SKEncodedImageFormat.Jpeg, 90))
                {
                    return jpeg.ToArray();
                }
            }
        }

        /// <summary>在圖片範圍內隨機選取每條干擾線的起點和終點。</summary>
        private static void DrawInterferenceLines(SKCanvas canvas, SKPaint paint)
        {
            const int lineCount = 10;
            var coordinates = new byte[lineCount * 4];
            using (var random = RandomNumberGenerator.Create())
            {
                random.GetBytes(coordinates);
            }

            paint.Color = SKColors.Red;
            paint.StrokeWidth = 1;
            for (int i = 0; i < coordinates.Length; i += 4)
            {
                canvas.DrawLine(
                    coordinates[i] * Width / 256f, coordinates[i + 1] * Height / 256f,
                    coordinates[i + 2] * Width / 256f, coordinates[i + 3] * Height / 256f, paint);
            }
        }
    }
}
