using Service.EnumTax;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Service.Data
{
    /// <summary>
    /// 客戶運價（應收費用）明細，每個地區、重量段一筆。
    /// </summary>
    [Table("CustomerFreightPriceDetail", Schema = "dbo")]
    public sealed class CustomerFreightPriceDetailEntity
    {
        /// <summary>
        /// 資料庫自動編號。
        /// </summary>
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        /// <summary>
        /// 客戶運價主檔識別碼。
        /// </summary>
        [ForeignKey(nameof(Price))]
        public int CustomerFreightPriceId { get; set; }

        /// <summary>
        /// 地區；空白代表不分地區。
        /// </summary>
        public FreightArea? Area { get; set; }

        /// <summary>
        /// 重量段起（KG），由同地區前一段的重量段止推算。
        /// </summary>
        public decimal WeightFrom { get; set; }

        /// <summary>
        /// 重量段止（KG），包含此重量。
        /// </summary>
        public decimal WeightTo { get; set; }

        /// <summary>
        /// 續重起（KG），從此重量開始計算續重。
        /// </summary>
        public decimal ExtraWeightFrom { get; set; }

        /// <summary>
        /// 基本運費。
        /// </summary>
        public decimal BaseFee { get; set; }

        /// <summary>
        /// 續重KG，計算續重的公斤單位。
        /// </summary>
        public decimal ExtraWeightUnit { get; set; }

        /// <summary>
        /// 每一單位續重KG的加價。
        /// </summary>
        public decimal ExtraFee { get; set; }

        /// <summary>
        /// 所屬客戶運價主檔。
        /// </summary>
        public CustomerFreightPriceEntity Price { get; set; }
    }
}
