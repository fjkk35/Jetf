using Org.BouncyCastle.Crypto.Generators;
using Service.Services.WorkDay;
using Service.Tests.Support;
using System;
using Xunit;

namespace Service.Tests.Extensions
{
    /// <summary>既有資料已用這些演算法儲存，升級後結果必須相同。預期值由 openssl 與 md5sum 獨立產生。</summary>
    public class SecurityTests
    {
        private const string PlainText = "JETF測試123";
        private const string CipherText = "zDMEDyIYn8dtOQZ3lQL5gg==";
        private readonly _BaseService _service = new WorkDayService(TestDatabase.Jetf(), TestDatabase.DataCenter());

        [Fact]
        public void AES加解密與既有密文相容()
        {
            Assert.Equal(CipherText, _service.AesEncrypt(PlainText));
            Assert.Equal(PlainText, _service.AesDecrypt(CipherText));
            Assert.Null(_service.AesEncrypt(string.Empty));
            Assert.Null(_service.AesDecrypt(null));
        }

        [Fact]
        public void MD5為大寫十六進位()
            => Assert.Equal("B8B0900B900F4059AD659E23ADFF6E00", _service.ToMD5(PlainText));

        [Fact]
        public void BCrypt雜湊可驗證且每次不同()
        {
            var first = BCrypt.Net.BCrypt.HashPassword(PlainText, 4);
            var second = BCrypt.Net.BCrypt.HashPassword(PlainText, 4);

            Assert.StartsWith("$2a$04$", first);
            Assert.NotEqual(first, second);
            Assert.True(OpenBsdBCrypt.CheckPassword(first, PlainText.ToCharArray()));
            Assert.False(OpenBsdBCrypt.CheckPassword(first, "錯誤密碼".ToCharArray()));
            Assert.Throws<ArgumentException>(() => BCrypt.Net.BCrypt.HashPassword(" ", 4));
        }
    }
}
