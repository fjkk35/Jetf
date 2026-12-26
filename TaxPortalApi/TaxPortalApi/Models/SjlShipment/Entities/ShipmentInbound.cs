using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TaxPortalApi.Models.SjlShipment.Entities;

/// <summary>
/// 貨件回倉資料，只包含更新處理方式所需的欄位。
/// </summary>
[Table("ShipmentInbound", Schema = "dbo")]
public sealed class ShipmentInbound
{
    /// <summary>
    /// 資料主鍵。
    /// </summary>
    [Key]
    public int Id { get; set; }

    /// <summary>
    /// 進口方式：空運、海運；不明貨件為空值。
    /// </summary>
    public string? DataType { get; set; }

    /// <summary>
    /// 單號。
    /// </summary>
    public string? TrackingNo { get; set; }

    /// <summary>
    /// 客戶代碼。
    /// </summary>
    public string? CustCode { get; set; }

    /// <summary>
    /// 稅金。
    /// </summary>
    public int? Tax { get; set; }

    /// <summary>
    /// 報關費。
    /// </summary>
    public int? Ccfee { get; set; }

    /// <summary>
    /// 到付款。
    /// </summary>
    public int? Cod { get; set; }

    /// <summary>
    /// 手續費。
    /// </summary>
    public int? Fee { get; set; }

    /// <summary>
    /// 處理方式代碼。
    /// </summary>
    public ShipmentInboundProcessType? ProcessType { get; set; }

    /// <summary>
    /// 重出派件公司代碼。
    /// </summary>
    public ShipmentInboundProcessTransNo? ProcessTransNo { get; set; }

    /// <summary>
    /// 處理後的收件人。
    /// </summary>
    public string? ProcessImporter { get; set; }

    /// <summary>
    /// 處理後的收件人電話。
    /// </summary>
    public string? ProcessImporterPhone { get; set; }

    /// <summary>
    /// 處理後的收件人地址。
    /// </summary>
    public string? ProcessImporterAddr { get; set; }

    /// <summary>
    /// 門市店號。
    /// </summary>
    public string? StoreCode { get; set; }

    /// <summary>
    /// 門市名稱。
    /// </summary>
    public string? StoreName { get; set; }

    /// <summary>
    /// 重出運費支付方代碼。
    /// </summary>
    public ShipmentInboundFreightPayerNo? FreightPayerNo { get; set; }

    /// <summary>
    /// 重出運費。
    /// </summary>
    public int? FreightFee { get; set; }

    /// <summary>
    /// 客服處理時間。
    /// </summary>
    public DateTime? ProcessTime { get; set; }

    /// <summary>
    /// 客服處理人員。
    /// </summary>
    public string? ProcessOpe { get; set; }

    /// <summary>
    /// 車牌號碼。
    /// </summary>
    public string? CarNo { get; set; }

    /// <summary>
    /// 預計自取日期。
    /// </summary>
    public DateTime? PickupTime { get; set; }

    /// <summary>
    /// 備註。
    /// </summary>
    public string? Remark { get; set; }

    /// <summary>
    /// 出庫日期。儲存時會檢查是否和讀取時相同，避免更新到剛出庫的貨件。
    /// </summary>
    [ConcurrencyCheck]
    public DateTime? OutboundDate { get; set; }
}
