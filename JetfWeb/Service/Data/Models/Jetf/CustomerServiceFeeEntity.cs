using System.ComponentModel.DataAnnotations.Schema;

namespace Service.Data
{
    /// <summary>
    /// 客戶的作業服務費百分比。
    /// </summary>
    [Table("CustomerServiceFee", Schema = "dbo")]
    public sealed class CustomerServiceFeeEntity : CustomerPeriodEntity
    {
        /// <summary>
        /// 作業服務費百分比，3 代表 3%。
        /// </summary>
        public decimal Rate { get; set; }
    }
}
