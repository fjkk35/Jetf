using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Service.Data
{
    /// <summary>
    /// 新遞代收貨款人工調整紀錄，每次提交均保留一筆，包含未成功寫入原檔的申請。
    /// </summary>
    [Table("SeaShenzhenCodAdjustmentLog", Schema = "dbo")]
    public class SeaShenzhenCodAdjustmentLogEntity
    {
        /// <summary>調整紀錄主鍵。</summary>
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long Id { get; set; }

        /// <summary>託運單號。</summary>
        [Required, StringLength(50)]
        public string JetfSerial { get; set; }

        /// <summary>提交調整的登入帳號。</summary>
        [Required, StringLength(50)]
        public string AdjustmentUser { get; set; }

        /// <summary>提交調整的時間。</summary>
        public DateTime CreatedTime { get; set; }

        /// <summary>傳送前從託運原檔讀取的到付款。</summary>
        public double? OriginalCc { get; set; }

        /// <summary>本次申請調整的到付款，失敗時仍保留申請金額。</summary>
        public int RequestedCc { get; set; }

        /// <summary>到付款成功寫入託運原檔的時間，未寫入時為空。</summary>
        public DateTime? AppliedTime { get; set; }

        /// <summary>建立物流傳送紀錄前拒絕調整的原因，例如原檔版本已變更。</summary>
        [StringLength(200)]
        public string RejectionReason { get; set; }

        /// <summary>本次調整對應的物流傳送紀錄主鍵，傳送前遭拒時為空。</summary>
        public long? SeaShenzhenHctSendLogId { get; set; }

        /// <summary>保存新竹物流請求、回應及傳送結果的紀錄。</summary>
        [ForeignKey(nameof(SeaShenzhenHctSendLogId))]
        public SeaShenzhenHctSendLogEntity HctSendLog { get; set; }
    }
}
