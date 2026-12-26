using System.ComponentModel;

namespace TaxPortalApi.Models.SjlShipment.Entities;

/// <summary>
/// 重出派件公司，代碼與名稱需和 JetfWeb 的 ShipmentInboundProcessTransNo 一致；名稱會寫入編輯紀錄。
/// </summary>
public enum ShipmentInboundProcessTransNo : byte
{
    [Description("新竹物流")]
    Hct = 1,

    [Description("黑貓")]
    TCat = 2,

    [Description("7-11")]
    SevenEleven = 3,

    [Description("郵局")]
    Post = 4
}
