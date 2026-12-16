using Service.EnumTax;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Service.Data
{
    /// <summary>
    /// 新遞託運主號的清關資料，每個主號一筆。
    /// </summary>
    [Table("SeaShenzhenClearanceDate", Schema = "dbo")]
    public class SeaShenzhenClearanceDateEntity
    {
        /// <summary>資料庫自動編號。</summary>
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        /// <summary>主提單號碼。</summary>
        [Required, StringLength(100)]
        public string MainNumber { get; set; }

        /// <summary>匯入日期，採用上傳託運資料時選擇的資料日期。</summary>
        [Column(TypeName = "date")]
        public DateTime DataDate { get; set; }

        /// <summary>報關行。</summary>
        public SeaShenzhenTaxDataType DataType { get; set; }

        /// <summary>人工填寫的清關日期，尚未填寫時為空。</summary>
        [Column(TypeName = "date")]
        public DateTime? ClearanceDate { get; set; }

        /// <summary>首次匯入此主號的建立人員。</summary>
        [StringLength(50)]
        public string CreatedUser { get; set; }

        /// <summary>首次匯入此主號的建立時間。</summary>
        public DateTime CreatedTime { get; set; }

        /// <summary>最後修改清關日期的人員。</summary>
        [StringLength(50)]
        public string ModifiedUser { get; set; }

        /// <summary>最後修改清關日期的時間。</summary>
        public DateTime? ModifiedTime { get; set; }

        /// <summary>查詢後若有其他異動，避免覆蓋新資料。</summary>
        [Timestamp]
        public byte[] RowVersion { get; set; }
    }
}
