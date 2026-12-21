using System;
using System.Configuration;

namespace JETFTAX.Infrastructure
{
    /// <summary>
    /// MVC 5 主機的設定入口。部署環境可用 JETF_ 前綴的環境變數覆寫 Web.config。
    /// </summary>
    internal static class JetfSettings
    {
        public static string DefaultConnection =>
            Required(nameof(DefaultConnection), Connection(nameof(DefaultConnection)));

        public static string HangfireConnection => Connection(nameof(HangfireConnection)) ?? DefaultConnection;

        public static string SsoLoginSecretKey =>
            Required(nameof(SsoLoginSecretKey), Setting(nameof(SsoLoginSecretKey)));

        /// <summary>AI 助手執行查詢用的唯讀連線；未設定時改用主連線（仍只允許 SELECT 並一律回滾）。</summary>
        public static string AiReadOnlyConnection => Connection(nameof(AiReadOnlyConnection));

        /// <summary>AI 助手使用的 Claude 模型。</summary>
        public static string AiAssistantModel => Setting(nameof(AiAssistantModel)) ?? "claude-haiku-5-5";

        /// <summary>AI 助手的思考強度（low、medium、high、xhigh、max）。</summary>
        public static string AiAssistantEffort => Setting(nameof(AiAssistantEffort)) ?? "medium";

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

        private static string Connection(string name) =>
            EnvironmentValue(name) ?? NonBlank(ConfigurationManager.ConnectionStrings[name]?.ConnectionString);

        private static string Setting(string name) =>
            EnvironmentValue(name) ?? NonBlank(ConfigurationManager.AppSettings[name]);

        private static string EnvironmentValue(string name) =>
            NonBlank(Environment.GetEnvironmentVariable("JETF_" + name));

        private static string NonBlank(string value) => string.IsNullOrWhiteSpace(value) ? null : value;

        private static string Required(string name, string value)
        {
            if (value == null)
                throw new ConfigurationErrorsException($"缺少必要設定 {name}。");

            return value;
        }
    }
}
