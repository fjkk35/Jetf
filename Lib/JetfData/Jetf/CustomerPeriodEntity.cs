using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Service.Data
{
    /// <summary>
    /// 依客戶設定、有起迄日期的資料共用欄位；運價與各項費用使用。
    /// </summary>
    public abstract class CustomerPeriodEntity
    {
        /// <summary>
        /// 資料庫自動編號。
        /// </summary>
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        /// <summary>
        /// 客戶類型，SEA 海運或 AIR 空運。
        /// </summary>
        [Required]
        [StringLength(10)]
        public string CustType { get; set; }

        /// <summary>
        /// 客戶代號；海運為 SYS_CUST.CUST_CODE，空運為 SYS_CUST.OLD_CODE。
        /// </summary>
        [Required]
        [StringLength(20)]
        public string CustCode { get; set; }

        /// <summary>
        /// 運價開始日期。
        /// </summary>
        [Column(TypeName = "date")]
        public DateTime StartDate { get; set; }

        /// <summary>
        /// 運價結束日期，包含當天。
        /// </summary>
        [Column(TypeName = "date")]
        public DateTime EndDate { get; set; }

        /// <summary>
        /// 建立人員。
        /// </summary>
        [StringLength(50)]
        public string CreatedUser { get; set; }

        /// <summary>
        /// 建立時間。
        /// </summary>
        public DateTime CreatedTime { get; set; }

        /// <summary>
        /// 最後修改人員。
        /// </summary>
        [StringLength(50)]
        public string UpdatedUser { get; set; }

        /// <summary>
        /// 最後修改時間。
        /// </summary>
        public DateTime? UpdatedTime { get; set; }
    }
}
