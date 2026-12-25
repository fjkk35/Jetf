using Service.EnumTax;
using Service.Files;
using Service.Services;
using Service.Tests.Support;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Xunit;

namespace Service.Tests.Files
{
    /// <summary>上傳、附件與一次性下載的保存及存取限制。</summary>
    public class FileStoreTests
    {
        [Fact]
        public void 同名上傳檔不會互相覆寫()
        {
            using (var directory = new TemporaryDirectory())
            {
                var storage = Storage(directory);

                var first = storage.SaveUpload(Content("第一份"), "原檔.xlsx", "固定.xlsx");
                var second = storage.SaveUpload(Content("第二份"), "原檔.xlsx", "固定.xlsx");

                Assert.NotEqual(first, second);
                Assert.Equal("第一份", File.ReadAllText(first));
                Assert.Equal("第二份", File.ReadAllText(second));
                storage.DeleteUpload(first);
                Assert.False(File.Exists(first));
            }
        }

        [Theory]
        [InlineData("惡意.exe", null)]
        [InlineData("原檔.xlsx", "改名.csv")]
        [InlineData("原檔.xlsx", "..\\逃逸.xlsx")]
        [InlineData("原檔.xlsx", "../逃逸.xlsx")]
        public void 拒絕不支援的格式與目錄跳脫(string originalName, string storedName)
        {
            using (var directory = new TemporaryDirectory())
            {
                Assert.Throws<InvalidDataException>(() => Storage(directory).SaveUpload(Content("內容"), originalName, storedName));
                Assert.Empty(Directory.GetFiles(directory.Root, "*", SearchOption.AllDirectories));
            }
        }

        [Fact]
        public void 空白檔案不保留()
        {
            using (var directory = new TemporaryDirectory())
            {
                Assert.Throws<InvalidDataException>(() => Storage(directory).SaveUpload(new MemoryStream(), "空白.xlsx"));
                Assert.Empty(Directory.GetFiles(directory.Root, "*", SearchOption.AllDirectories));
            }
        }

        [Fact]
        public void 附件只能讀取指定目錄的檔案()
        {
            using (var directory = new TemporaryDirectory())
            {
                var storage = Storage(directory);
                var path = storage.SaveAttachment(Content("附件"), "照片.png");
                var outside = directory.Combine("外部.txt");
                File.WriteAllText(outside, "外部");

                using (var stream = storage.OpenAttachment(Path.GetFileName(path))) Assert.NotNull(stream);
                using (var stream = storage.OpenAttachment(path)) Assert.NotNull(stream);
                Assert.Null(storage.OpenAttachment(outside));
                Assert.Null(storage.OpenAttachment("..\\外部.txt"));
                Assert.Null(storage.OpenAttachment("不存在.png"));
            }
        }

        [Fact]
        public void 下載檔只能由原登入者的工作階段取用一次()
        {
            using (var directory = new TemporaryDirectory())
            {
                var store = new DownloadFileStore(directory.Root);
                var owner = new FileDownloadService(store, new User("A"), "session-1");
                var id = owner.Save(Encoding.UTF8.GetBytes("報表"));

                Assert.Null(new FileDownloadService(store, new User("B"), "session-1").OpenOnce(id));
                Assert.Null(new FileDownloadService(store, new User("A"), "session-2").OpenOnce(id));
                Assert.Null(owner.OpenOnce("不是識別碼"));
                using (var stream = owner.OpenOnce(id))
                using (var reader = new StreamReader(stream)) Assert.Equal("報表", reader.ReadToEnd());
                Assert.Null(owner.OpenOnce(id));
            }
        }

        [Fact]
        public void 未登入不可建立下載檔()
        {
            using (var directory = new TemporaryDirectory())
            {
                var service = new FileDownloadService(new DownloadFileStore(directory.Root), new User(string.Empty), "session-1");
                Assert.Throws<InvalidOperationException>(() => service.Save(new byte[] { 1 }));
            }
        }

        [Fact]
        public void 只清理過期且符合命名規則的下載檔()
        {
            using (var directory = new TemporaryDirectory())
            {
                var expired = directory.Combine($"jetf-{new string('A', 64)}.download");
                var current = directory.Combine($"jetf-{new string('B', 64)}.download");
                var other = directory.Combine("jetf-其他.download");
                foreach (var path in new[] { expired, current, other }) File.WriteAllText(path, "x");
                File.SetLastWriteTimeUtc(expired, DateTime.UtcNow.AddDays(-2));
                File.SetLastWriteTimeUtc(other, DateTime.UtcNow.AddDays(-2));

                new DownloadFileStore(directory.Root).CleanPreviousDays();

                Assert.False(File.Exists(expired));
                Assert.True(File.Exists(current));
                Assert.True(File.Exists(other));
            }
        }

        private static FileStorageService Storage(TemporaryDirectory directory) => new FileStorageService(
            directory.Combine("上傳"), directory.Combine("附件"), directory.Combine("範例"), directory.Combine("報表"));

        private static MemoryStream Content(string text) => new MemoryStream(Encoding.UTF8.GetBytes(text));

        /// <summary>測試用的登入者。</summary>
        private sealed class User : ICurrentUser
        {
            public User(string userId) => UserId = userId;

            public string UserId { get; }

            public string UserName => UserId;

            public bool IsAuthenticated => UserId.Length > 0;

            public IReadOnlyList<string> Partners => Array.Empty<string>();

            public IReadOnlyList<string> Authorities => Array.Empty<string>();

            public bool HasAuthority(Authority authority) => Authorities.Contains(authority.ToString());
        }
    }
}
