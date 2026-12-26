using System.ComponentModel.DataAnnotations;

namespace TaxPortalApi.Models.SjlShipment;

/// <summary>
/// 捷利通知新竹物流收退貨的請求內容。
/// </summary>
public sealed class SjlReturnNoticeRequest
{
    /// <summary>
    /// 派遣單位。
    /// </summary>
    [Required(ErrorMessage = "派遣單位必填")]
    [StringLength(50, ErrorMessage = "派遣單位最多 50 字元")]
    public string DispatchUnit { get; init; } = string.Empty;

    /// <summary>
    /// 原物流貨號。
    /// </summary>
    [Required(ErrorMessage = "原物流貨號必填")]
    [StringLength(50, ErrorMessage = "原物流貨號最多 50 字元")]
    public string OriginalTrackingNo { get; init; } = string.Empty;

    /// <summary>
    /// 退貨人名稱。
    /// </summary>
    [Required(ErrorMessage = "退貨人名稱必填")]
    [StringLength(100, ErrorMessage = "退貨人名稱最多 100 字元")]
    public string ReturnerName { get; init; } = string.Empty;

    /// <summary>
    /// 退貨人電話。
    /// </summary>
    [Required(ErrorMessage = "退貨人電話必填")]
    [StringLength(50, ErrorMessage = "退貨人電話最多 50 字元")]
    public string ReturnerPhone { get; init; } = string.Empty;

    /// <summary>
    /// 退貨人地址。
    /// </summary>
    [Required(ErrorMessage = "退貨人地址必填")]
    [StringLength(300, ErrorMessage = "退貨人地址最多 300 字元")]
    public string ReturnerAddr { get; init; } = string.Empty;

    /// <summary>
    /// 收件人名稱。
    /// </summary>
    [Required(ErrorMessage = "收件人名稱必填")]
    [StringLength(100, ErrorMessage = "收件人名稱最多 100 字元")]
    public string ReceiverName { get; init; } = string.Empty;

    /// <summary>
    /// 收件人電話。
    /// </summary>
    [Required(ErrorMessage = "收件人電話必填")]
    [StringLength(50, ErrorMessage = "收件人電話最多 50 字元")]
    public string ReceiverPhone { get; init; } = string.Empty;

    /// <summary>
    /// 收件人地址。
    /// </summary>
    [Required(ErrorMessage = "收件人地址必填")]
    [StringLength(300, ErrorMessage = "收件人地址最多 300 字元")]
    public string ReceiverAddr { get; init; } = string.Empty;

    /// <summary>
    /// 請款客代。
    /// </summary>
    [Required(ErrorMessage = "請款客代必填")]
    [StringLength(50, ErrorMessage = "請款客代最多 50 字元")]
    public string BillingCustCode { get; init; } = string.Empty;

    /// <summary>
    /// 客代站所。
    /// </summary>
    [Required(ErrorMessage = "客代站所必填")]
    [StringLength(50, ErrorMessage = "客代站所最多 50 字元")]
    public string BillingStation { get; init; } = string.Empty;

    /// <summary>
    /// 退貨人到站號碼。
    /// </summary>
    [Required(ErrorMessage = "退貨人到站號碼必填")]
    [StringLength(50, ErrorMessage = "退貨人到站號碼最多 50 字元")]
    public string ReturnerStationNo { get; init; } = string.Empty;

    /// <summary>
    /// 退貨物流貨號，不可與已通知過的重複。
    /// </summary>
    [Required(ErrorMessage = "退貨物流貨號必填")]
    [StringLength(50, ErrorMessage = "退貨物流貨號最多 50 字元")]
    public string ReturnTrackingNo { get; init; } = string.Empty;

    /// <summary>
    /// 指定取貨日，格式 yyyy-MM-dd，可不填。
    /// </summary>
    public DateOnly? PickupDate { get; init; }

    /// <summary>
    /// 件數，至少 1 件。
    /// </summary>
    [Range(1, int.MaxValue, ErrorMessage = "件數必填且至少為 1")]
    public int Pieces { get; init; }
}
