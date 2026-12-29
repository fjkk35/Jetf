using System.ComponentModel.DataAnnotations.Schema;

namespace Service.Data
{
    /// <summary>
    /// 客戶的櫃務費，依櫃數收取。
    /// </summary>
    [Table("CustomerContainerFee", Schema = "dbo")]
    public sealed class CustomerContainerFeeEntity : CustomerPeriodEntity
    {
        /// <summary>
        /// 每一櫃的費用。
        /// </summary>
        public decimal FeePerContainer { get; set; }
    }
}
