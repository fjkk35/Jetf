using System.ComponentModel;

namespace TaxPortalApi.Models.SjlShipment.Entities;

/// <summary>
/// 重出運費支付方，代碼與名稱需和 JetfWeb 的 ShipmentInboundFreightPayerNo 一致；名稱會寫入編輯紀錄。
/// </summary>
public enum ShipmentInboundFreightPayerNo : byte
{
    [Description("收件人")]
    Consignee = 1,

    [Description("客戶")]
    Customer = 2,

    [Description("捷豐")]
    Jetf = 3
}
