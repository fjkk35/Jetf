using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Service.Data
{
    /// <summary>
    /// 新竹物流向捷豐請款的新遞貨件明細，由新遞帳單上傳，每個明細表號一筆。
    /// </summary>
    [Table("SeaShenzhenHctBill", Schema = "dbo")]
    public class SeaShenzhenHctBillEntity
    {
        /// <summary>資料庫自動編號。</summary>
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        /// <summary>請款客代_主代號。</summary>
        [StringLength(50)]
        public string BillCustMainNo { get; set; }

        /// <summary>請款客代_次代號。</summary>
        [StringLength(50)]
        public string BillCustSubNo { get; set; }

        /// <summary>請款客代_檢查碼。</summary>
        [StringLength(50)]
        public string BillCustCheckNo { get; set; }

        /// <summary>發送日。</summary>
        [Column(TypeName = "date")]
        public DateTime ShipDate { get; set; }

        /// <summary>明細表號，對應新遞託運資料的託運單號，不可重複。</summary>
        [Required, StringLength(50)]
        public string JetfSerial { get; set; }

        /// <summary>明細表號次代號。</summary>
        [StringLength(50)]
        public string SerialSubNo { get; set; }

        /// <summary>明細表號修正碼。</summary>
        [StringLength(50)]
        public string SerialRevisionNo { get; set; }

        /// <summary>發送站。</summary>
        [StringLength(50)]
        public string SendStation { get; set; }

        /// <summary>出貨人。</summary>
        [StringLength(200)]
        public string Sender { get; set; }

        /// <summary>到著站。</summary>
        [StringLength(50)]
        public string ArrivalStation { get; set; }

        /// <summary>收貨人。</summary>
        [StringLength(200)]
        public string ReceiverName { get; set; }

        /// <summary>總件數。</summary>
        public int Quantity { get; set; }

        /// <summary>總重量KG，新竹物流的計費重量。</summary>
        public decimal Gw { get; set; }

        /// <summary>本款。</summary>
        public decimal BaseFee { get; set; }

        /// <summary>接費。</summary>
        public decimal PickupFee { get; set; }

        /// <summary>送費。</summary>
        public decimal DeliveryFee { get; set; }

        /// <summary>特服費。</summary>
        public decimal SpecialServiceFee { get; set; }

        /// <summary>聯運費。</summary>
        public decimal IntermodalFee { get; set; }

        /// <summary>附加費用，新竹物流收取的代收手續費。</summary>
        public decimal AdditionalFee { get; set; }

        /// <summary>請款金額。</summary>
        public decimal BillAmount { get; set; }

        /// <summary>請款書號碼。</summary>
        [StringLength(50)]
        public string BillNo { get; set; }

        /// <summary>客戶用傳票_管理號碼。</summary>
        [StringLength(200)]
        public string CustomerRefNo { get; set; }

        /// <summary>明細表種類，例如元付、代收貸款。</summary>
        [StringLength(50)]
        public string BillType { get; set; }

        /// <summary>客戶名稱，新竹物流請款的對象。</summary>
        [StringLength(200)]
        public string CustName { get; set; }

        /// <summary>請款站所。</summary>
        [StringLength(50)]
        public string BillStation { get; set; }

        /// <summary>首次上傳的人員。</summary>
        [StringLength(50)]
        public string CreatedUser { get; set; }

        /// <summary>首次上傳的時間。</summary>
        public DateTime CreatedTime { get; set; }

        /// <summary>最後重新上傳的人員，沒有重新上傳過為空。</summary>
        [StringLength(50)]
        public string UpdatedUser { get; set; }

        /// <summary>最後重新上傳的時間，沒有重新上傳過為空。</summary>
        public DateTime? UpdatedTime { get; set; }
    }
}
