namespace TaxPortalApi.Infrastructure.Options;

/// <summary>
/// 捷利 API 簽章設定。
/// </summary>
public sealed class SjlShipmentApiOptions
{
    /// <summary>
    /// 設定區段名稱。
    /// </summary>
    public const string SectionName = "SjlShipmentApi";

    /// <summary>
    /// 與捷利約定的 HMAC-SHA256 金鑰，不可與其他串接方共用。
    /// </summary>
    public string SecretKey { get; init; } = string.Empty;
}
