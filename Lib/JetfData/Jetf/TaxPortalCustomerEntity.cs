using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Service.Data
{
    /// <summary>
    /// jetf.dbo.TaxPortalCustomer。
    /// </summary>
    [Table("TaxPortalCustomer", Schema = "dbo")]
    public sealed class TaxPortalCustomerEntity
    {
        /// <summary>
        /// 資料列識別碼。
        /// </summary>
        [Key]
        [Column("Id")]
        public int Id { get; set; }

        /// <summary>
        /// Tax Portal 使用者識別碼。
        /// </summary>
        [Column("TaxPortalUserId")]
        public int TaxPortalUserId { get; set; }

        /// <summary>
        /// 客戶代碼。
        /// </summary>
        [Column("CustCode")]
        public string CustCode { get; set; }
    }
}
