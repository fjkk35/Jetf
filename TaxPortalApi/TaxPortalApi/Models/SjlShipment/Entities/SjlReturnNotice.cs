using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TaxPortalApi.Models.SjlShipment.Entities;

/// <summary>
/// 捷利通知新竹物流收退貨資料，供貨件回倉作業使用。
/// </summary>
[Table("SjlReturnNotice", Schema = "dbo")]
public sealed class SjlReturnNotice
{
    /// <summary>
    /// 資料主鍵。
    /// </summary>
    [Key]
    public int Id { get; set; }

    /// <summary>
    /// 派遣單位。
    /// </summary>
    public string DispatchUnit { get; set; } = string.Empty;

    /// <summary>
    /// 原物流貨號，對應 ShipmentInbound.TrackingNo。
    /// </summary>
    public string OriginalTrackingNo { get; set; } = string.Empty;

    /// <summary>
    /// 退貨人名稱。
    /// </summary>
    public string ReturnerName { get; set; } = string.Empty;

    /// <summary>
    /// 退貨人電話。
    /// </summary>
    public string ReturnerPhone { get; set; } = string.Empty;

    /// <summary>
    /// 退貨人地址。
    /// </summary>
    public string ReturnerAddr { get; set; } = string.Empty;

    /// <summary>
    /// 收件人名稱。
    /// </summary>
    public string ReceiverName { get; set; } = string.Empty;

    /// <summary>
    /// 收件人電話。
    /// </summary>
    public string ReceiverPhone { get; set; } = string.Empty;

    /// <summary>
    /// 收件人地址。
    /// </summary>
    public string ReceiverAddr { get; set; } = string.Empty;

    /// <summary>
    /// 請款客代。
    /// </summary>
    public string BillingCustCode { get; set; } = string.Empty;

    /// <summary>
    /// 客代站所。
    /// </summary>
    public string BillingStation { get; set; } = string.Empty;

    /// <summary>
    /// 退貨人到站號碼。
    /// </summary>
    public string ReturnerStationNo { get; set; } = string.Empty;

    /// <summary>
    /// 退貨物流貨號，對應 ShipmentInbound.ReturnTrackingNo，不可重複。
    /// </summary>
    public string ReturnTrackingNo { get; set; } = string.Empty;

    /// <summary>
    /// 指定取貨日。
    /// </summary>
    public DateOnly? PickupDate { get; set; }

    /// <summary>
    /// 件數。
    /// </summary>
    public int Pieces { get; set; }

    /// <summary>
    /// 收到通知的時間。
    /// </summary>
    public DateTime CreatedTime { get; set; }
}
