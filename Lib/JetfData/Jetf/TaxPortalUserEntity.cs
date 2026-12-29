using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Service.Data
{
    /// <summary>
    /// TaxPortalApi 登入帳號。
    /// </summary>
    [Table("TaxPortalUser", Schema = "dbo")]
    public sealed class TaxPortalUserEntity
    {
        /// <summary>
        /// 使用者識別碼。
        /// </summary>
        [Key]
        [Column("Id")]
        public long Id { get; set; }

        /// <summary>
        /// 登入帳號。
        /// </summary>
        [Required]
        [Column("UserName")]
        public string UserName { get; set; }

        /// <summary>
        /// BCrypt 雜湊後的密碼。
        /// </summary>
        [Required]
        [Column("Password")]
        public string Password { get; set; }
    }
}
