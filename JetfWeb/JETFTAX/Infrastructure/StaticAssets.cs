using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Primitives;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace JETFTAX.Infrastructure
{
    /// <summary>
    /// 公開的 JS、CSS 與圖片，以及 BundleConfig 定義的合併檔。
    /// 只有 <see cref="Folders"/> 內的檔案可由網址直接讀取，設定檔、上傳檔與範例檔都不公開。
    /// </summary>
    public sealed class StaticAssets
    {
        /// <summary>可由網址直接讀取的資料夾。</summary>
        public static readonly string[] Folders = { "Scripts", "Content", "fonts", "img" };

        private readonly string _root;
        private readonly bool _bundled;
        private readonly ConcurrentDictionary<string, Bundle> _bundles = new ConcurrentDictionary<string, Bundle>(StringComparer.OrdinalIgnoreCase);
        private readonly ConcurrentDictionary<string, string> _hashes = new ConcurrentDictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public StaticAssets(IWebHostEnvironment environment)
        {
            _root = environment.ContentRootPath;
            // 開發時逐一載入原始檔，方便在瀏覽器除錯。
            _bundled = !environment.IsDevelopment();
            foreach (var folder in Folders)
            {
                var files = new PhysicalFileProvider(Path.Combine(_root, folder));
                ChangeToken.OnChange(() => files.Watch("**/*"), Clear);
            }
        }

        /// <summary>頁面要載入的網址（以 ~/ 開頭）。合併檔與有版本需求的檔案會加上內容雜湊，更新後瀏覽器會重新下載。</summary>
        public IEnumerable<string> Urls(string path)
        {
            if (!BundleConfig.Bundles.TryGetValue(path, out var sources)) return new[] { path };
            return _bundled ? new[] { $"{path}?v={GetBundle(path).Hash}" } : Files(sources).Select(file => $"~/{file}");
        }

        /// <summary>檔案網址加上內容雜湊。</summary>
        public string Versioned(string path) => $"{path}?v={_hashes.GetOrAdd(path, HashFile)}";

        /// <summary>合併檔的內容。</summary>
        internal Bundle GetBundle(string path) => _bundles.GetOrAdd(path, key =>
        {
            var content = new StringBuilder();
            foreach (var file in Files(BundleConfig.Bundles[key]))
                content.Append(File.ReadAllText(Path.Combine(_root, file))).Append(key.StartsWith("~/bundles/", StringComparison.OrdinalIgnoreCase) ? "\n;\n" : "\n");

            var bytes = Encoding.UTF8.GetBytes(content.ToString());
            return new Bundle(bytes, Hash(bytes));
        });

        /// <summary>結尾為 /* 時包含子資料夾的全部 js。</summary>
        internal IEnumerable<string> Files(IEnumerable<string> sources) => sources.SelectMany<string, string>(source => source.EndsWith("/*", StringComparison.Ordinal)
            ? Directory.EnumerateFiles(Path.Combine(_root, source.TrimEnd('*')), "*.js", SearchOption.AllDirectories)
                .Select(file => Path.GetRelativePath(_root, file).Replace('\\', '/'))
                .OrderBy(file => file, StringComparer.OrdinalIgnoreCase)
            : new[] { source });

        private void Clear()
        {
            _bundles.Clear();
            _hashes.Clear();
        }

        private string HashFile(string path)
        {
            var file = Path.Combine(_root, path.TrimStart('~', '/'));
            return File.Exists(file) ? Hash(File.ReadAllBytes(file)) : string.Empty;
        }

        private static string Hash(byte[] content) => Convert.ToHexString(SHA256.HashData(content)).Substring(0, 32);

        /// <summary>合併檔內容與雜湊。</summary>
        internal sealed class Bundle
        {
            public Bundle(byte[] content, string hash)
            {
                Content = content;
                Hash = hash;
            }

            public byte[] Content { get; }

            public string Hash { get; }
        }
    }

    /// <summary>檢視中的 @Scripts.Render。</summary>
    public sealed class ScriptRenderer : AssetRenderer
    {
        public ScriptRenderer(StaticAssets assets, IHttpContextAccessor context) : base(assets, context)
        {
        }

        protected override string Tag(string url) => $"<script src=\"{url}\"></script>";
    }

    /// <summary>檢視中的 @Styles.Render。</summary>
    public sealed class StyleRenderer : AssetRenderer
    {
        public StyleRenderer(StaticAssets assets, IHttpContextAccessor context) : base(assets, context)
        {
        }

        protected override string Tag(string url) => $"<link href=\"{url}\" rel=\"stylesheet\"/>";
    }
}
