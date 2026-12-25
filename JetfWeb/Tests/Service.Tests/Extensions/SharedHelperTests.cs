using Dapper;
using Service.Extensions;
using Service.Helpers;
using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using Xunit;

namespace Service.Tests.Extensions
{
    /// <summary>查詢條件、快取、驗證碼與批次等共用工具。</summary>
    public sealed class SharedHelperTests
    {
        [Fact]
        public void 條件成立才加入SQL與參數()
        {
            var parameters = new DynamicParameters();
            var sql = new StringBuilder().WhereIf(true, "A = 1").WhereIf(false, "B = 1").WhereIf(true, " ")
                .WhereIf(true, "C = @C", parameters, value => value.Add("C", 5)).WhereIf(false, "D = @D", parameters, value => value.Add("D", 6));

            Assert.Equal($"AND A = 1{Environment.NewLine}AND C = @C{Environment.NewLine}", sql.ToString());
            Assert.Equal(new[] { "C" }, parameters.ParameterNames);
            Assert.Equal(5, parameters.Get<int>("C"));
        }

        [Fact]
        public void 條件成立才篩選資料()
        {
            var values = new[] { 1, 2, 3 }.AsQueryable();
            Assert.Equal(new[] { 3 }, values.WhereIf(true, value => value > 2));
            Assert.Equal(3, values.WhereIf(false, value => value > 2).Count());
        }

        [Fact]
        public void 分批保留順序與最後不足一批的資料() =>
            Assert.Equal(new[] { "1,2", "3,4", "5" }, Enumerable.Range(1, 5).Batch(2).Select(batch => string.Join(",", batch)));

        [Fact]
        public void 快取只在沒有資料時重新取得()
        {
            var key = Guid.NewGuid().ToString();
            var calls = 0;

            Assert.Equal((1, 1), (CacheHelper.GetOrAdd(key, () => ++calls), CacheHelper.GetOrAdd(key, () => ++calls)));
            Assert.Equal(2, CacheHelper.GetOrAdd(key, () => ++calls, isRewrite: true));
            CacheHelper.Remove(key);
            Assert.False(CacheHelper.Exist(key));
        }

        [Fact]
        public void 驗證碼為可開啟的JPEG圖片()
        {
            using (var image = Image.FromStream(new MemoryStream(CaptchaRenderer.RenderJpeg("12345"))))
            {
                Assert.Equal(System.Drawing.Imaging.ImageFormat.Jpeg.Guid, image.RawFormat.Guid);
                Assert.True(image.Width > 0 && image.Height > 0);
            }
        }

        [Fact]
        public void Big5與系統編碼可讀寫中文()
        {
            Assert.Equal(new byte[] { 0xA4, 0xA4, 0xA4, 0xE5 }, EncodingHelper.Big5.GetBytes("中文"));
            Assert.Equal("中文", EncodingHelper.Big5.GetString(new byte[] { 0xA4, 0xA4, 0xA4, 0xE5 }));
        }
    }
}
