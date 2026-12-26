using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;
using TaxPortalApi.Infrastructure.Exceptions;
using TaxPortalApi.Infrastructure.Options;

namespace TaxPortalApi.Infrastructure.Security;

/// <summary>
/// 驗證捷利 API 的時間戳與 HMAC-SHA256 簽章。
/// 簽章原文為「{X-Timestamp}\n{API 路徑}\n{原始 Request Body}」，在模型繫結前以收到的原始內容驗證，任何欄位被竄改都會失敗。
/// </summary>
/// <param name="options">簽章金鑰設定。</param>
/// <param name="timeProvider">時間來源。</param>
public sealed class SjlSignatureFilter(
    IOptions<SjlShipmentApiOptions> options,
    TimeProvider timeProvider) : IAsyncAuthorizationFilter
{
    /// <summary>
    /// 時間戳 Header 名稱。
    /// </summary>
    public const string TimestampHeader = "X-Timestamp";

    /// <summary>
    /// 簽章 Header 名稱。
    /// </summary>
    public const string SignatureHeader = "X-Signature";

    private const int AllowedClockSkewSeconds = 180;

    /// <summary>
    /// 驗證請求簽章，失敗時拋出 API 例外。
    /// </summary>
    /// <param name="context">授權篩選器內容。</param>
    /// <exception cref="ApiException">金鑰未設定、時間戳超出有效範圍或簽章不符。</exception>
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        if (string.IsNullOrWhiteSpace(options.Value.SecretKey))
        {
            throw new ApiException(StatusCodes.Status503ServiceUnavailable, "簽章金鑰未設定");
        }

        var request = context.HttpContext.Request;
        var now = timeProvider.GetUtcNow().ToUnixTimeSeconds();
        if (!long.TryParse(request.Headers[TimestampHeader], NumberStyles.None, CultureInfo.InvariantCulture, out var timestamp)
            || Math.Abs(now - timestamp) > AllowedClockSkewSeconds)
        {
            throw new ApiException(StatusCodes.Status401Unauthorized, $"{TimestampHeader} 超出有效時間");
        }

        request.EnableBuffering();
        request.Body.Position = 0;
        using var body = new MemoryStream();
        await request.Body.CopyToAsync(body, context.HttpContext.RequestAborted);
        request.Body.Position = 0;

        // 路徑納入簽章，避免同一份內容與簽章被拿去呼叫另一支 API。Path 不含部署的虛擬目錄。
        using var hmac = IncrementalHash.CreateHMAC(HashAlgorithmName.SHA256, Encoding.UTF8.GetBytes(options.Value.SecretKey));
        hmac.AppendData(Encoding.UTF8.GetBytes($"{timestamp.ToString(CultureInfo.InvariantCulture)}\n{request.Path.Value}\n"));
        hmac.AppendData(body.GetBuffer(), 0, (int)body.Length);
        var expected = Convert.ToHexString(hmac.GetHashAndReset()).ToLowerInvariant();

        var supplied = request.Headers[SignatureHeader].ToString().ToLowerInvariant();
        if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(supplied)))
        {
            throw new ApiException(StatusCodes.Status401Unauthorized, $"{SignatureHeader} 驗證失敗");
        }
    }
}
