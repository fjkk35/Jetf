using System;

namespace JETFTAX.Tests.Support
{
    /// <summary>
    /// 使用網站既有的 JETF_ 環境變數覆寫設定，只影響測試程序。位址刻意無效，避免誤連正式資料庫。
    /// </summary>
    internal static class TestSettings
    {
        public const string SsoSecret = "unit-test-secret";

        public static void Apply()
        {
            foreach (var name in new[] { "DefaultConnection", "HangfireConnection", "AiReadOnlyConnection" })
                Environment.SetEnvironmentVariable($"JETF_{name}", "Server=unit-test.invalid;Database=jetf;Integrated Security=true;Connect Timeout=1");
            Environment.SetEnvironmentVariable("JETF_SsoLoginSecretKey", SsoSecret);
            Environment.SetEnvironmentVariable("JETF_HangfireEnabled", "false");
        }
    }
}
