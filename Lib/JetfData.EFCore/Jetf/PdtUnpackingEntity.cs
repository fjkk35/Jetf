using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Service.Data
{
    /// <summary>
    /// PDT 拆袋掃描紀錄。資料表沒有主鍵，標示的主鍵只供 EF Core 新增資料使用，不可用來查詢單筆或更新。
    /// 建立時間 CrtDateTime 由資料庫預設值產生，不對應。
    /// </summary>
    [Table("PdtUnpacking", Schema = "dbo")]
    public sealed class PdtUnpackingEntity
    {
        /// <summary>
        /// API 名稱：BagNo 為掃描袋號、TrackingNo 為掃描分提單號。
        /// </summary>
        [Key]
        [Column("API", Order = 0)]
        [StringLength(30)]
        public string Api { get; set; }

        /// <summary>
        /// 作業地區。
        /// </summary>
        [Column("DataType")]
        [StringLength(100)]
        public string DataType { get; set; }

        /// <summary>
        /// 袋號。
        /// </summary>
        [Key]
        [Column("BagNo", Order = 1)]
        [StringLength(100)]
        public string BagNo { get; set; }

        /// <summary>
        /// 分提單號，掃描袋號時為空值。
        /// </summary>
        [Column("TrackingNo")]
        [StringLength(100)]
        public string TrackingNo { get; set; }

        /// <summary>
        /// 上傳人員。
        /// </summary>
        [Key]
        [Column("UploadOpe", Order = 2)]
        [StringLength(10)]
        public string UploadOpe { get; set; }

        /// <summary>
        /// 上傳時間。
        /// </summary>
        [Key]
        [Column("UploadTime", Order = 3, TypeName = "datetime")]
        public DateTime UploadTime { get; set; }
    }
}
