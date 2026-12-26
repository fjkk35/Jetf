using System.ComponentModel;

namespace TaxPortalApi.Models.SjlShipment.Entities;

/// <summary>
/// 貨件回倉處理方式，代碼與名稱需和 JetfWeb 的 ShipmentInboundProcessType 一致；名稱會寫入編輯紀錄。
/// </summary>
public enum ShipmentInboundProcessType : byte
{
    [Description("開新單號重出")]
    NewTrackingNo = 1,

    [Description("原單轉出")]
    TransferFromOriginal = 2,

    [Description("退回現場")]
    ReturnToSite = 3,

    [Description("自提")]
    SelfPickup = 4,

    [Description("銷毀")]
    Destroy = 5,

    [Description("加入退運清單")]
    AddToReturnShipment = 6,

    [Description("開箱確認內容物狀況")]
    InspectContents = 7,

    [Description("確認外箱面單")]
    ConfirmOuterLabel = 8,

    [Description("暫存資料")]
    TempData = 9,

    [Description("過系統轉出")]
    TransferBySystem = 10
}
