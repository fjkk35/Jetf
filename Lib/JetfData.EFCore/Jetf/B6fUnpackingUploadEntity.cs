using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Service.Data
{
    /// <summary>
    /// 空運申請拆袋資料，PDT 掃描袋號與分提單號時用來判斷是否需要拆出。
    /// </summary>
    [Table("B6F_UNPACKING_UPLOAD", Schema = "dbo")]
    public sealed class B6fUnpackingUploadEntity
    {
        /// <summary>
        /// 主號。
        /// </summary>
        [Key]
        [Column("MAINNUMBER", Order = 0)]
        [StringLength(100)]
        public string MainNumber { get; set; }

        /// <summary>
        /// 袋號。
        /// </summary>
        [Key]
        [Column("BAGNO", Order = 1)]
        [StringLength(100)]
        public string BagNo { get; set; }

        /// <summary>
        /// 分提單號。
        /// </summary>
        [Key]
        [Column("TRACKINGNO", Order = 2)]
        [StringLength(100)]
        public string TrackingNo { get; set; }

        /// <summary>
        /// 備註。
        /// </summary>
        [Column("REMARK")]
        [StringLength(200)]
        public string Remark { get; set; }

        /// <summary>
        /// 袋號掃描人員。
        /// </summary>
        [Column("SCAN_UPLOAD_OPE")]
        [StringLength(10)]
        public string ScanUploadOpe { get; set; }

        /// <summary>
        /// 袋號掃描時間。
        /// </summary>
        [Column("SCAN_UPLOAD_TIME", TypeName = "datetime")]
        public DateTime? ScanUploadTime { get; set; }

        /// <summary>
        /// 分提單號掃描人員，空字串代表尚未掃描。
        /// </summary>
        [Column("SCAN_UPLOAD_OPE2")]
        [StringLength(10)]
        public string ScanUploadOpe2 { get; set; }

        /// <summary>
        /// 分提單號掃描時間。
        /// </summary>
        [Column("SCAN_UPLOAD_TIME2", TypeName = "datetime")]
        public DateTime? ScanUploadTime2 { get; set; }
    }
}
