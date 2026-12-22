using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Service.Data
{
    /// <summary>
    /// 新遞物流貨號的新竹物流配送狀態，每個物流貨號一筆。
    /// </summary>
    [Table("SeaShenzhenHctDelivery", Schema = "dbo")]
    public class SeaShenzhenHctDeliveryEntity
    {
        /// <summary>配送狀態主鍵。</summary>
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        /// <summary>物流貨號，對應託運原檔的託運單號。</summary>
        [Required, StringLength(50)]
        public string JetfSerial { get; set; }

        /// <summary>發送日期，最早一筆貨況的時間。</summary>
        public DateTime ShipDate { get; set; }

        /// <summary>配送日期，最新一筆貨況的時間。</summary>
        public DateTime DeliveryDate { get; set; }

        /// <summary>配送狀態，最新一筆貨況的說明。</summary>
        [StringLength(500)]
        public string DeliveryStatus { get; set; }

        /// <summary>更新貨況時間，貨況沒有變化時不更新。</summary>
        public DateTime UpdatedTime { get; set; }
    }
}
