namespace PdtPortalApi.Models.Responses;

/// <summary>
/// 登入結果，Data 表示帳號是否存在。
/// </summary>
public sealed class LoginResponse : ApiResponse<bool>
{
    /// <summary>
    /// 登入帳號設定的 PDT 作業地區。
    /// </summary>
    public string? PdtDataType { get; init; }
}
