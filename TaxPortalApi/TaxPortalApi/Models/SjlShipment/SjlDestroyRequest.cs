using System.ComponentModel.DataAnnotations;

namespace TaxPortalApi.Models.SjlShipment;

/// <summary>
/// 銷毀貨件的請求內容。
/// </summary>
public sealed class SjlDestroyRequest
{
    /// <summary>
    /// 單號，貨件回倉處理的單號（原物流貨號）。
    /// </summary>
    [Required(ErrorMessage = "單號必填")]
    [StringLength(50, ErrorMessage = "單號最多 50 字元")]
    public string TrackingNo { get; init; } = string.Empty;

    /// <summary>
    /// 備註，不傳時保留原值，傳空字串會清空。
    /// </summary>
    [StringLength(200, ErrorMessage = "備註最多 200 字元")]
    public string? Remark { get; init; }
}
