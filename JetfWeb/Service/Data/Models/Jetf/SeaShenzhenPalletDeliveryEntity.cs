using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Service.Data
{
    /// <summary>
    /// 新遞貨件轉棧板配送紀錄，同一託運單號只有一筆。
    /// </summary>
    [Table("SeaShenzhenPalletDelivery", Schema = "dbo")]
    public class SeaShenzhenPalletDeliveryEntity
    {
        [Key]
        [Column("Id")]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        /// <summary>
        /// 派送單號，對應 SeaShenzhenOriginal 的託運單號(條碼號)。
        /// </summary>
        [Column("JetfSerial")]
        [StringLength(50)]
        public string JetfSerial { get; set; }

        /// <summary>
        /// 新竹物流棧板費。
        /// </summary>
        [Column("HctPalletFee")]
        public int HctPalletFee { get; set; }

        /// <summary>
        /// 新遞同意棧板費，供貨件轉棧板配送查詢及匯出使用。
        /// </summary>
        [Column("ShenzhenAgreedPalletFee")]
        public int ShenzhenAgreedPalletFee { get; set; }

        /// <summary>
        /// 新竹代收金額，用於同步到付款應收未收明細。
        /// </summary>
        [Column("Cod")]
        public int Cod { get; set; }

        /// <summary>
        /// 輸入人員。
        /// </summary>
        [Column("CreatedUser")]
        public string CreatedUser { get; set; }

        /// <summary>
        /// 輸入時間。
        /// </summary>
        [Column("CreatedTime")]
        public DateTime CreatedTime { get; set; }

        /// <summary>
        /// 最後修改人員，未修改過為 null。
        /// </summary>
        [Column("UpdatedUser")]
        public string UpdatedUser { get; set; }

        /// <summary>
        /// 最後修改時間，未修改過為 null。
        /// </summary>
        [Column("UpdatedTime")]
        public DateTime? UpdatedTime { get; set; }
    }
}
