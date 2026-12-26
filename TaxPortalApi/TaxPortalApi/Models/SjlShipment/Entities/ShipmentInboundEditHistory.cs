using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TaxPortalApi.Models.SjlShipment.Entities;

/// <summary>
/// 貨件回倉欄位編輯紀錄。
/// </summary>
[Table("ShipmentInboundEditHistory", Schema = "dbo")]
public sealed class ShipmentInboundEditHistory
{
    /// <summary>
    /// 資料主鍵。
    /// </summary>
    [Key]
    public int Id { get; set; }

    /// <summary>
    /// 對應的貨件回倉資料 Id。
    /// </summary>
    public int ShipmentInboundId { get; set; }

    /// <summary>
    /// 被修改的欄位名稱。
    /// </summary>
    public string? FieldName { get; set; }

    /// <summary>
    /// 修改前的值。
    /// </summary>
    public string? OldValue { get; set; }

    /// <summary>
    /// 修改後的值。
    /// </summary>
    public string? NewValue { get; set; }

    /// <summary>
    /// 編輯時間。
    /// </summary>
    public DateTime EditTime { get; set; }

    /// <summary>
    /// 編輯人員。
    /// </summary>
    public string? EditUser { get; set; }
}
