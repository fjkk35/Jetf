using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Service.Data
{
    /// <summary>
    /// 新遞物流貨號的新竹物流貨況，相同貨況只保留一筆。
    /// </summary>
    [Table("SeaShenzhenHctTracking", Schema = "dbo")]
    public class SeaShenzhenHctTrackingEntity
    {
        /// <summary>貨況主鍵。</summary>
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long Id { get; set; }

        /// <summary>物流貨號，對應託運原檔的託運單號。</summary>
        [Required, StringLength(50)]
        public string JetfSerial { get; set; }

        /// <summary>新竹物流回傳的作業時間。</summary>
        public DateTime TrackingTime { get; set; }

        /// <summary>貨況說明。</summary>
        [StringLength(500)]
        public string Status { get; set; }

        /// <summary>貨況代碼，對應 <see cref="EnumTax.HctTrackingStatusCode"/> 的成員名稱。</summary>
        [StringLength(10)]
        public string StatusCode { get; set; }

        /// <summary>寫入時間。</summary>
        public DateTime CreatedTime { get; set; }
    }
}
