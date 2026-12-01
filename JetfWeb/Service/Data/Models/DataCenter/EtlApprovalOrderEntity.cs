using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Service.Data
{
    /// <summary>
    /// 海關核准回覆紀錄。
    /// </summary>
    [Table("ETL_APPROVAL_ORDER", Schema = "dbo")]
    public sealed class EtlApprovalOrderEntity
    {
        /// <summary>
        /// 資料流水號。
        /// </summary>
        [Key]
        [Column("ROW_ID")]
        public int RowId { get; set; }

        /// <summary>
        /// 分提單號。
        /// </summary>
        [Column("HAWB_NO")]
        public string HawbNo { get; set; }

        /// <summary>
        /// 海關回覆代碼。
        /// </summary>
        [Column("REPLY_CODE")]
        public int? ReplyCode { get; set; }

        /// <summary>
        /// 核准時間。
        /// </summary>
        [Column("APPROVAL_TIME")]
        public DateTime? ApprovalTime { get; set; }
    }
}
