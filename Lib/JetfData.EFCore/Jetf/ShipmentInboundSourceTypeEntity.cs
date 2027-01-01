using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Service.Data
{
    /// <summary>
    /// 貨件來源主檔，供手機 APP 入庫時選擇。代碼與 <see cref="Service.EnumTax.ShipmentInboundSourceType"/> 相同。
    /// </summary>
    [Table("ShipmentInboundSourceType", Schema = "dbo")]
    public sealed class ShipmentInboundSourceTypeEntity
    {
        /// <summary>
        /// 貨件來源代碼。
        /// </summary>
        [Key]
        [Column("Id")]
        public int Id { get; set; }

        /// <summary>
        /// 貨件來源名稱。
        /// </summary>
        [Column("SourceType")]
        public string SourceType { get; set; }
    }
}
