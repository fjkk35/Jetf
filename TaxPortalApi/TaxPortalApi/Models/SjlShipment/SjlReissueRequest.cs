using System.ComponentModel.DataAnnotations;

namespace TaxPortalApi.Models.SjlShipment;

/// <summary>
/// 以新竹物流開新單號重出的請求內容。重出運費與手續費由系統計算，不接受傳入。
/// </summary>
public sealed class SjlReissueRequest
{
    /// <summary>
    /// 單號，貨件回倉處理的單號（原物流貨號）。
    /// </summary>
    [Required(ErrorMessage = "單號必填")]
    [StringLength(50, ErrorMessage = "單號最多 50 字元")]
    public string TrackingNo { get; init; } = string.Empty;

    /// <summary>
    /// 重出收件人。
    /// </summary>
    [Required(ErrorMessage = "收件人必填")]
    [StringLength(100, ErrorMessage = "收件人最多 100 字元")]
    public string ReceiverName { get; init; } = string.Empty;

    /// <summary>
    /// 重出收件人電話。
    /// </summary>
    [Required(ErrorMessage = "電話必填")]
    [StringLength(50, ErrorMessage = "電話最多 50 字元")]
    public string ReceiverPhone { get; init; } = string.Empty;

    /// <summary>
    /// 重出宅配地址。
    /// </summary>
    [Required(ErrorMessage = "宅配地址必填")]
    [StringLength(300, ErrorMessage = "宅配地址最多 300 字元")]
    public string ReceiverAddr { get; init; } = string.Empty;

    /// <summary>
    /// 重出運費支付方：1 收件人（重出運費 120 元）、2 客戶、3 捷豐（重出運費皆為 0 元）。
    /// </summary>
    [Required(ErrorMessage = "重出運費支付方必填")]
    [Range(1, 3, ErrorMessage = "重出運費支付方只能是 1、2、3")]
    public byte? FreightPayerNo { get; init; }

    /// <summary>
    /// 稅金，沒有時傳 0，會覆蓋貨件原本的金額。
    /// </summary>
    [Required(ErrorMessage = "稅金必填")]
    [Range(0, int.MaxValue, ErrorMessage = "稅金不可小於 0")]
    public int? Tax { get; init; }

    /// <summary>
    /// 報關費，沒有時傳 0，會覆蓋貨件原本的金額。
    /// </summary>
    [Required(ErrorMessage = "報關費必填")]
    [Range(0, int.MaxValue, ErrorMessage = "報關費不可小於 0")]
    public int? Ccfee { get; init; }

    /// <summary>
    /// 到付款，沒有時傳 0，會覆蓋貨件原本的金額。
    /// </summary>
    [Required(ErrorMessage = "到付款必填")]
    [Range(0, int.MaxValue, ErrorMessage = "到付款不可小於 0")]
    public int? Cod { get; init; }

    /// <summary>
    /// 備註，不傳時保留原值，傳空字串會清空。
    /// </summary>
    [StringLength(200, ErrorMessage = "備註最多 200 字元")]
    public string? Remark { get; init; }
}
