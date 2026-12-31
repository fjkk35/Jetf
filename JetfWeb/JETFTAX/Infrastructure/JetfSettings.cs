using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System;

namespace JETFTAX.Infrastructure
{
    /// <summary>
    /// 網站設定的入口。部署環境可用 JETF_ 前綴的環境變數覆寫 appsettings.json。
    /// </summary>
    internal static class JetfSettings
    {
        private static IConfiguration _configuration;

        /// <summary>啟動時指定設定來源。</summary>
        public static void Use(IConfiguration configuration) => _configuration = configuration;

        public static string DefaultConnection =>
            Required(nameof(DefaultConnection), Connection(nameof(DefaultConnection)));

        /// <summary>是否執行排程；只有設定為 true 才執行。</summary>
        public static bool HangfireEnabled => bool.TryParse(Setting(nameof(HangfireEnabled)), out var enabled) && enabled;

        public static string HangfireConnection => Connection(nameof(HangfireConnection)) ?? DefaultConnection;

        public static string SsoLoginSecretKey =>
            Required(nameof(SsoLoginSecretKey), Setting(nameof(SsoLoginSecretKey)));

        /// <summary>AI 助手執行查詢用的唯讀連線；未設定時改用主連線（仍只允許 SELECT 並一律回滾）。</summary>
        public static string AiReadOnlyConnection => Connection(nameof(AiReadOnlyConnection));

        /// <summary>AI 助手使用的 Claude 模型。</summary>
        public static string AiAssistantModel => Setting(nameof(AiAssistantModel)) ?? "claude-haiku-5-5";

        /// <summary>AI 助手的思考強度（low、medium、high、xhigh、max）。</summary>
        public static string AiAssistantEffort => Setting(nameof(AiAssistantEffort)) ?? "medium";

        /// <summary>呼叫捷利倉庫通知 API 的金鑰，由捷利提供；空白時不傳送。</summary>
        public static string SjlWarehouseApiKey => Setting(nameof(SjlWarehouseApiKey));

        public static string AttachmentDirectory
        {
            get
            {
#if DEBUG
                return Setting("DebugAttachmentDirectory") ?? @"F:\UploadProcess";
#else
                return Setting(nameof(AttachmentDirectory)) ?? @"D:\UploadProcess";
#endif
            }
        }

        private static string Connection(string name)
        {
            var value = EnvironmentValue(name) ?? NonBlank(_configuration?.GetConnectionString(name));
            if (value == null) return null;

            // Microsoft.Data.SqlClient 預設要求加密並驗證憑證，內部 SQL Server 沒有受信任的憑證會連不上。
            // 連線字串沒有寫 Encrypt 時維持原本不加密的行為；有寫時以設定為準。
            var builder = new SqlConnectionStringBuilder(value);
            if (!builder.ShouldSerialize("Encrypt")) builder.Encrypt = SqlConnectionEncryptOption.Optional;
            return builder.ConnectionString;
        }

        private static string Setting(string name) =>
            EnvironmentValue(name) ?? NonBlank(_configuration?[name]);

        private static string EnvironmentValue(string name) =>
            NonBlank(Environment.GetEnvironmentVariable("JETF_" + name));

        private static string NonBlank(string value) => string.IsNullOrWhiteSpace(value) ? null : value;

        private static string Required(string name, string value)
        {
            if (value == null)
                throw new InvalidOperationException($"缺少必要設定 {name}。");

            return value;
        }
    }
}
